// Authenticated HTTP/JSON client for the Broker's owner contracts. Each call carries a Governance
// workload token scoped to the Broker audience. A timeout or lost response is reported as "unknown",
// never as failure: the Broker may have accepted the work, so status is later resolved by authority id.
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SecureMcp.Contracts.V1;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Governance.Modules.Execution;

public sealed class BrokerOptions
{
    public const string SectionName = "Broker";
    public string BaseUrl { get; init; } = "";
    public string RecipientScope { get; init; } = "aud-execution-broker";
    public int ImmediateWaitSeconds { get; init; } = 20;
}

public enum BrokerCallStatus
{
    Ok,
    NotFound,
    Rejected,
    Unknown,
}

public sealed class BrokerClient(HttpClient http, WorkloadTokenClient tokens, BrokerOptions options, ILogger<BrokerClient> logger)
{
    public async Task<(BrokerCallStatus Status, ExecutionStatus? Execution)> SubmitAsync(ExecutionSubmission submission, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(options.ImmediateWaitSeconds + 5));
        return await SendAsync<ExecutionStatus>(HttpMethod.Post, ContractRoutes.BrokerExecutions, submission, cts.Token, ct);
    }

    public Task<(BrokerCallStatus Status, ExecutionStatus? Execution)> GetByAuthorityAsync(Guid authorityId, CancellationToken ct) =>
        SendAsync<ExecutionStatus>(HttpMethod.Get, $"{ContractRoutes.BrokerExecutions}/by-authority/{authorityId}", null, ct, ct);

    public Task<(BrokerCallStatus Status, ExecutionStatus? Execution)> GetAsync(Guid executionId, CancellationToken ct) =>
        SendAsync<ExecutionStatus>(HttpMethod.Get, $"{ContractRoutes.BrokerExecutions}/{executionId}", null, ct, ct);

    public Task<(BrokerCallStatus Status, ExecutionStatus? Execution)> CancelAsync(Guid executionId, string reason, CancellationToken ct) =>
        SendAsync<ExecutionStatus>(HttpMethod.Post, $"{ContractRoutes.BrokerExecutions}/{executionId}/cancel", new ExecutionCancelRequest(executionId, reason), ct, ct);

    // Asks the Broker to establish an uncertain outcome from the target's receipt (never a re-execution).
    public Task<(BrokerCallStatus Status, ExecutionStatus? Execution)> ReconcileAsync(Guid executionId, CancellationToken ct) =>
        SendAsync<ExecutionStatus>(HttpMethod.Post, $"{ContractRoutes.BrokerExecutions}/{executionId}/reconcile", new { executionId }, ct, ct);

    public Task<(BrokerCallStatus Status, MetadataObserveResponse? Response)> ObserveMetadataAsync(MetadataObserveRequest request, CancellationToken ct) =>
        SendAsync<MetadataObserveResponse>(HttpMethod.Post, ContractRoutes.BrokerMetadataObserve, request, ct, ct);

    public Task<(BrokerCallStatus Status, AuditHead? Head)> GetAuditHeadAsync(CancellationToken ct) =>
        SendAsync<AuditHead>(HttpMethod.Get, ContractRoutes.BrokerAuditHead, null, ct, ct);

    private async Task<(BrokerCallStatus, T?)> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken sendToken, CancellationToken outer) where T : class
    {
        try
        {
            var token = await tokens.GetTokenAsync(options.RecipientScope, sendToken);
            using var request = new HttpRequestMessage(method, options.BaseUrl.TrimEnd('/') + path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body, body.GetType());
            }
            using var response = await http.SendAsync(request, sendToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return (BrokerCallStatus.NotFound, null);
            }
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
            {
                return (BrokerCallStatus.Rejected, await TryRead<T>(response, sendToken));
            }
            if (!response.IsSuccessStatusCode)
            {
                return (BrokerCallStatus.Unknown, null);
            }
            return (BrokerCallStatus.Ok, await response.Content.ReadFromJsonAsync<T>(sendToken));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException or WorkloadTokenException)
        {
            if (outer.IsCancellationRequested)
            {
                throw;
            }
            logger.LogWarning("Broker call {Path} did not complete: {ErrorType}", path, ex.GetType().Name);
            return (BrokerCallStatus.Unknown, null);
        }
    }

    private static async Task<T?> TryRead<T>(HttpResponseMessage response, CancellationToken ct) where T : class
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(ct);
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }
}
