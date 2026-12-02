// SDK request handlers of the governed virtual MCP server (ADR-04.01/04.03-04.08).
// The Gateway terminates MCP here and translates each supported operation into a typed Governance
// contract call. It never decides authorization itself and never contacts protected servers:
//  * tools/list and resources/* return only what Governance says this caller may see (private cache scope);
//  * tools/call maps governed outcomes onto revision-correct results: protocol error for unknown tools,
//    tool errors (isError) for denials/failures/uncertainty, MRTR input-required for pre-execution
//    clarification, and a Tasks handle for opted-in deferred work;
//  * tasks/get|update|cancel project Governance's durable lifecycle; task ids are locators only.
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Extensions.Tasks;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using SecureMcp.Contracts.V1;
using SecureMcp.Gateway.Governance;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Gateway.Mcp;

public sealed class GovernedHandlers(IHttpContextAccessor accessor, ILogger<GovernedHandlers> logger)
{
    public const string ClarificationKey = "governed_clarification";

    public async ValueTask<ListToolsResult> ListToolsAsync(RequestContext<ListToolsRequestParams> ctx, CancellationToken ct)
    {
        var (client, token, context) = Prepare(ctx.User, ctx.Server);
        var (status, discovery) = await client.DiscoverAsync(token, new DiscoveryRequest(context), ct);
        if (status != GovernanceCallStatus.Ok || discovery is null)
        {
            // Without a governed decision nothing is listed; this is not an empty catalog claim.
            throw new McpProtocolException("Governed discovery is temporarily unavailable.", McpErrorCode.InternalError);
        }
        return new ListToolsResult
        {
            Tools = discovery.Tools.Select(t => new Tool
            {
                Name = t.Name,
                Title = t.Title,
                Description = t.Description,
                InputSchema = t.InputSchema,
                OutputSchema = t.OutputSchema,
                Annotations = new ToolAnnotations { ReadOnlyHint = t.ReadOnly },
            }).ToList(),
            // Personalized listing: clients must not share it across principals.
            CacheScope = CacheScope.Private,
            TimeToLive = TimeSpan.FromSeconds(30),
        };
    }

    public async ValueTask<ResultOrAlternate<CallToolResult>> CallToolAsync(RequestContext<CallToolRequestParams> ctx, CancellationToken ct)
    {
        var (client, token, context) = Prepare(ctx.User, ctx.Server);
        var http = accessor.HttpContext;
        var parameters = ctx.Params ?? throw new McpProtocolException("Missing parameters.", McpErrorCode.InvalidParams);
        var taskRequested = ProtocolProfile.ClientDeclaresTasks(parameters, http);
        var clarification = ProtocolProfile.ClientSupportsClarification(ctx.Server, parameters, http);

        ClarificationContinuation? continuation = null;
        if (parameters.RequestState is { Length: > 0 } state)
        {
            // MRTR continuation. requestState is an opaque server-issued reference; Governance validates it.
            if (state.Length > 200 || parameters.InputResponses is null || !parameters.InputResponses.TryGetValue(ClarificationKey, out var response))
            {
                throw new McpProtocolException("Invalid or incomplete continuation.", McpErrorCode.InvalidParams);
            }
            var elicit = response.Deserialize(InputResponse.ElicitResultJsonTypeInfo);
            if (elicit?.Action != "accept" || elicit.Content is null)
            {
                return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = "Clarification was declined; nothing was executed." }] };
            }
            continuation = new ClarificationContinuation(state, elicit.Content.ToDictionary(p => p.Key, p => p.Value));
        }

        JsonObject? arguments = null;
        if (parameters.Arguments is { } args)
        {
            arguments = new JsonObject();
            foreach (var (key, value) in args)
            {
                arguments[key] = JsonNode.Parse(value.GetRawText());
            }
        }
        var submissionKey = parameters.Meta?["io.securemcp/submissionKey"]?.GetValue<string>();
        var (status, response2) = await client.InvokeAsync(token, new InvocationRequest(context, parameters.Name, arguments, submissionKey, taskRequested, clarification, continuation), ct);
        if (status == GovernanceCallStatus.Unauthorized)
        {
            throw new McpProtocolException("Caller identity could not be established.", McpErrorCode.InvalidRequest);
        }
        if (status != GovernanceCallStatus.Ok || response2 is null)
        {
            return ToolError(GovernedOutcome.Unavailable, null, "GOVERNANCE_UNAVAILABLE",
                "Governance did not answer in time. If the request was accepted it continues; retry with the same submission key, or check status before retrying.");
        }
        if (!GovernedOutcome.All.Contains(response2.Outcome))
        {
            // Unknown outcome values are never treated as success (fail closed).
            return ToolError(GovernedOutcome.Unavailable, response2.OperationId, "OUTCOME_UNKNOWN_TO_GATEWAY", "The governed outcome could not be interpreted; nothing is assumed to have happened.");
        }

        switch (response2.Outcome)
        {
            case GovernedOutcome.UnknownTool:
                throw new McpProtocolException($"Unknown tool: {parameters.Name}", McpErrorCode.InvalidParams);
            case GovernedOutcome.ClarificationRequired when response2.Clarification is { } c:
                throw new InputRequiredException(new Dictionary<string, InputRequest>
                {
                    [ClarificationKey] = InputRequest.ForElicitation(new ElicitRequestParams
                    {
                        Mode = "form",
                        Message = c.Message,
                        RequestedSchema = new ElicitRequestParams.RequestSchema
                        {
                            Properties = new Dictionary<string, ElicitRequestParams.PrimitiveSchemaDefinition>
                            {
                                [c.FieldName] = new ElicitRequestParams.TitledSingleSelectEnumSchema
                                {
                                    Title = c.FieldTitle,
                                    OneOf = c.Options.Select(o => new ElicitRequestParams.EnumSchemaOption { Const = o.Value, Title = o.Title }).ToList(),
                                },
                            },
                            Required = [c.FieldName],
                        },
                    }),
                }, c.InteractionId);
        }

        if (taskRequested && response2.Task is { } task)
        {
            // Only returned after Governance durably recorded the lifecycle (task handle == locator only).
            return ResultOrAlternate<CallToolResult>.FromAlternate(new CreateTaskResult
            {
                TaskId = task.TaskId,
                Status = McpTaskStatus.Working,
                StatusMessage = task.StatusMessage,
                CreatedAt = task.CreatedAt,
                LastUpdatedAt = task.LastUpdatedAt,
                TimeToLive = task.TtlMs is { } ttl ? TimeSpan.FromMilliseconds(ttl) : null,
                PollIntervalMs = task.PollIntervalMs,
            }, McpTasksJsonContext.Default.CreateTaskResult);
        }
        return ToResult(response2);
    }

    internal static CallToolResult ToResult(InvocationResponse response)
    {
        if (response.Result is { } result)
        {
            return new CallToolResult
            {
                Content = [new TextContentBlock { Text = result.Text }],
                StructuredContent = result.StructuredContent is null ? null : JsonSerializer.SerializeToElement(result.StructuredContent),
                IsError = result.IsError,
            };
        }
        // Non-terminal or rejected outcomes: explicit, never presented as execution success.
        var structured = new JsonObject
        {
            ["outcome"] = response.Outcome,
            ["operationId"] = response.OperationId?.ToString(),
            ["reasonCode"] = response.ReasonCode,
            ["executionConfirmed"] = false,
        };
        var isError = response.Outcome is not (GovernedOutcome.PendingApproval or GovernedOutcome.Accepted);
        return new CallToolResult
        {
            Content = [new TextContentBlock { Text = response.Message }],
            StructuredContent = JsonSerializer.SerializeToElement(structured),
            IsError = isError,
        };
    }

    private static CallToolResult ToolError(string outcome, Guid? operationId, string reason, string message) => new()
    {
        Content = [new TextContentBlock { Text = message }],
        StructuredContent = JsonSerializer.SerializeToElement(new JsonObject { ["outcome"] = outcome, ["operationId"] = operationId?.ToString(), ["reasonCode"] = reason, ["executionConfirmed"] = false }),
        IsError = true,
    };

    public async ValueTask<ListResourcesResult> ListResourcesAsync(RequestContext<ListResourcesRequestParams> ctx, CancellationToken ct)
    {
        var (client, token, context) = Prepare(ctx.User, ctx.Server);
        var (status, discovery) = await client.DiscoverAsync(token, new DiscoveryRequest(context), ct);
        if (status != GovernanceCallStatus.Ok || discovery is null)
        {
            throw new McpProtocolException("Governed discovery is temporarily unavailable.", McpErrorCode.InternalError);
        }
        return new ListResourcesResult
        {
            Resources = discovery.Resources.Select(r => new Resource { Uri = r.Uri, Name = r.Name, Description = r.Description, MimeType = r.MimeType }).ToList(),
            CacheScope = CacheScope.Private,
        };
    }

    public async ValueTask<ReadResourceResult> ReadResourceAsync(RequestContext<ReadResourceRequestParams> ctx, CancellationToken ct)
    {
        var (client, token, context) = Prepare(ctx.User, ctx.Server);
        var uri = ctx.Params?.Uri ?? "";
        if (uri.Length is 0 or > 200)
        {
            throw new McpProtocolException("Invalid resource URI.", McpErrorCode.InvalidParams);
        }
        var (status, read) = await client.ReadResourceAsync(token, new ResourceReadRequest(context, uri), ct);
        if (status != GovernanceCallStatus.Ok || read is null)
        {
            throw new McpProtocolException("Resource read is temporarily unavailable.", McpErrorCode.InternalError);
        }
        if (read.Outcome != GovernedOutcome.Completed || read.Text is null)
        {
            // Unknown and unauthorized URIs are indistinguishable (no metadata disclosure).
            throw new McpProtocolException("Resource not found.", McpErrorCode.ResourceNotFound);
        }
        return new ReadResourceResult
        {
            Contents = [new TextResourceContents { Uri = read.Uri, MimeType = read.MimeType, Text = read.Text }],
            CacheScope = CacheScope.Private,
        };
    }

    // ---- Tasks extension methods (application-owned adapter over Governance's durable lifecycle) ----

    public async ValueTask<JsonNode?> TasksGetAsync(RequestContext<JsonNode?> ctx, CancellationToken ct)
    {
        var taskId = RequireTaskRequest(ctx);
        var (client, token, context) = Prepare(ctx.User, ctx.Server);
        var (status, op) = await client.StatusAsync(token, new OperationStatusRequest(context, null, taskId), ct);
        if (status == GovernanceCallStatus.NotFound || (status == GovernanceCallStatus.Ok && op?.Task is null))
        {
            throw new McpProtocolException("Failed to retrieve task: Task not found", McpErrorCode.InvalidParams);
        }
        if (status != GovernanceCallStatus.Ok || op is null)
        {
            throw new McpProtocolException("Task status temporarily unavailable.", McpErrorCode.InternalError);
        }
        var t = op.Task!;
        var ttlSpan = t.TtlMs is { } ttl ? TimeSpan.FromMilliseconds(ttl) : (TimeSpan?)null;
        GetTaskResult result = t.Status switch
        {
            "completed" => new CompletedTaskResult
            {
                TaskId = t.TaskId, CreatedAt = t.CreatedAt, LastUpdatedAt = t.LastUpdatedAt,
                Result = JsonSerializer.SerializeToElement(ToResult(new InvocationResponse(op.Outcome, op.OperationId, null, op.StatusMessage, op.Result, null, null)), McpJsonUtilities.DefaultOptions),
            },
            "cancelled" => new CancelledTaskResult { TaskId = t.TaskId, CreatedAt = t.CreatedAt, LastUpdatedAt = t.LastUpdatedAt },
            _ => new WorkingTaskResult { TaskId = t.TaskId, CreatedAt = t.CreatedAt, LastUpdatedAt = t.LastUpdatedAt },
        };
        result.StatusMessage = t.StatusMessage;
        result.TimeToLive = ttlSpan;
        result.PollIntervalMs = t.PollIntervalMs;
        return JsonSerializer.SerializeToNode(result, McpTasksJsonContext.Default.GetTaskResult);
    }

    public async ValueTask<JsonNode?> TasksCancelAsync(RequestContext<JsonNode?> ctx, CancellationToken ct)
    {
        var taskId = RequireTaskRequest(ctx);
        var (client, token, context) = Prepare(ctx.User, ctx.Server);
        var (status, _) = await client.CancelAsync(token, new OperationCancelRequest(context, null, taskId), ct);
        if (status == GovernanceCallStatus.NotFound)
        {
            throw new McpProtocolException("Failed to cancel task: Task not found", McpErrorCode.InvalidParams);
        }
        if (status != GovernanceCallStatus.Ok)
        {
            throw new McpProtocolException("Task cancellation temporarily unavailable.", McpErrorCode.InternalError);
        }
        // Acknowledgement only: cancellation is cooperative and never proof that nothing happened.
        return JsonSerializer.SerializeToNode(new CancelTaskResult(), McpTasksJsonContext.Default.CancelTaskResult);
    }

    public async ValueTask<JsonNode?> TasksUpdateAsync(RequestContext<JsonNode?> ctx, CancellationToken ct)
    {
        var taskId = RequireTaskRequest(ctx);
        var (client, token, context) = Prepare(ctx.User, ctx.Server);
        // This profile never puts tasks into input_required, so no responses are outstanding; per the
        // extension they are ignored. Task input can never approve anything. Ownership is still checked.
        var (status, _) = await client.StatusAsync(token, new OperationStatusRequest(context, null, taskId), ct);
        if (status == GovernanceCallStatus.NotFound)
        {
            throw new McpProtocolException("Failed to update task: Task not found", McpErrorCode.InvalidParams);
        }
        return JsonSerializer.SerializeToNode(new UpdateTaskResult(), McpTasksJsonContext.Default.UpdateTaskResult);
    }

    private string RequireTaskRequest(RequestContext<JsonNode?> ctx)
    {
        var http = accessor.HttpContext;
        var meta = ctx.Params?["_meta"]?[MetaKeys.ClientCapabilities] as JsonObject;
        var declares = ProtocolProfile.IsModern(http) && meta?["extensions"] is JsonObject ext && ext.ContainsKey(ProtocolProfile.TasksExtension);
        if (!declares)
        {
            throw new McpProtocolException("Missing required client capability: " + ProtocolProfile.TasksExtension, McpErrorCode.MissingRequiredClientCapability);
        }
        var taskId = ctx.Params?["taskId"]?.GetValue<string>();
        if (string.IsNullOrEmpty(taskId) || taskId.Length > 100)
        {
            throw new McpProtocolException("Invalid taskId.", McpErrorCode.InvalidParams);
        }
        return taskId;
    }

    private (GovernanceGatewayClient Client, string Token, IngressContext Context) Prepare(System.Security.Claims.ClaimsPrincipal? user, McpServer server)
    {
        var http = accessor.HttpContext ?? throw new McpProtocolException("No HTTP context.", McpErrorCode.InternalError);
        var principal = user is null ? null : VerifiedPrincipal.FromClaims(user);
        // MCP operations are human-delegated in this profile; machine-only callers are not admitted.
        if (principal is not { IsHuman: true, ClientId: { Length: > 0 } clientId })
        {
            throw new McpProtocolException("A human principal using an enrolled client is required.", McpErrorCode.InvalidRequest);
        }
        var header = http.Request.Headers.Authorization.ToString();
        var token = header.StartsWith("Bearer ", StringComparison.Ordinal) ? header[7..] : throw new McpProtocolException("Missing bearer token.", McpErrorCode.InvalidRequest);
        var delegation = http.Request.Headers["X-SecureMcp-Delegation"].FirstOrDefault();
        if (delegation is { Length: > 64 })
        {
            delegation = null;
        }
        var version = ProtocolProfile.HeaderVersion(http) ?? ProtocolProfile.Legacy;
        logger.LogDebug("Governed MCP operation for client {ClientId}", clientId);
        return (http.RequestServices.GetRequiredService<GovernanceGatewayClient>(), token, new IngressContext(clientId, delegation, version, null));
    }
}
