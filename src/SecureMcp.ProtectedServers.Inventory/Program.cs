// inventory-mcp: stateless Streamable HTTP MCP server over an isolated synthetic stock database.
// Security behavior:
//  * tools/list requires the metadata API key (Broker metadata observation path);
//  * tools/call requires an "X-Target-Credential" header carrying a short-lived database username/password
//    that Vault issued to the Broker for exactly this execution. The server uses it to connect to the
//    target database, so the DATABASE enforces the credential's scope (read-only vs write role), and once
//    the Broker revokes the lease the credential stops working;
//  * adjust_stock is idempotent per logical operation key (target-side deduplication in the database),
//    which is what qualifies the Broker to retry it once after an uncertain transport failure.
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Npgsql;
using SecureMcp.ServiceDefaults.Hosting;
using SecureMcp.ServiceDefaults.Security;

var builder = WebApplication.CreateBuilder(args);
builder.AddSecureMcpDefaults("SecureMcp.Inventory");
builder.UseTlsListeners((8443, "mcp"));
var metadataKey = SecretFiles.ReadRequired(builder.Configuration["Auth:MetadataKeyFile"], "inventory metadata key");
var dbHost = builder.Configuration["Target:Host"] ?? "inventory-db";
var caFile = builder.Configuration["Target:CaCertificateFile"] ?? "/run/ca/ca.crt";
builder.Services.AddHttpContextAccessor();

builder.Services.AddMcpServer(options =>
{
    options.ServerInfo = new Implementation { Name = "inventory-mcp", Version = "1.0.0" };
    options.Capabilities = new ServerCapabilities { Tools = new ToolsCapability { ListChanged = false } };
    options.Handlers.ListToolsHandler = (ctx, _) =>
    {
        if (ctx.User?.IsInRole("metadata") != true && ctx.User?.IsInRole("target") != true)
        {
            throw new McpProtocolException("Not authorized.", McpErrorCode.InvalidRequest);
        }
        return ValueTask.FromResult(new ListToolsResult { Tools = Tools() });
    };
    options.Handlers.CallToolHandler = async (ctx, ct) =>
    {
        var credential = ctx.User?.FindFirst("target_credential")?.Value;
        if (credential is null)
        {
            throw new McpProtocolException("A target credential is required.", McpErrorCode.InvalidRequest);
        }
        var args = ctx.Params?.Arguments ?? new Dictionary<string, JsonElement>();
        var separator = credential.IndexOf(':', StringComparison.Ordinal);
        var csb = new NpgsqlConnectionStringBuilder
        {
            Host = dbHost, Database = "inventory", Username = credential[..separator], Password = credential[(separator + 1)..],
            SslMode = SslMode.VerifyFull, RootCertificate = caFile, Timeout = 5, Pooling = false, GssEncryptionMode = GssEncryptionMode.Disable,
        };
        await using var connection = new NpgsqlConnection(csb.ConnectionString);
        try
        {
            await connection.OpenAsync(ct);
        }
        catch (PostgresException)
        {
            // Revoked, expired or wrong credentials are rejected by the target itself.
            return Error("none", "TARGET_AUTH_FAILED");
        }
        try
        {
            switch (ctx.Params?.Name)
            {
                case "get_stock":
                {
                    await using var cmd = new NpgsqlCommand("SELECT sku, quantity, warehouse FROM items WHERE sku = @sku", connection);
                    cmd.Parameters.AddWithValue("sku", Str(args, "item"));
                    await using var reader = await cmd.ExecuteReaderAsync(ct);
                    return await reader.ReadAsync(ct)
                        ? Ok(new JsonObject { ["sku"] = reader.GetString(0), ["quantity"] = reader.GetInt32(1), ["warehouse"] = reader.GetString(2), ["effect"] = "none" })
                        : Error("none", "UNKNOWN_ITEM");
                }
                case "adjust_stock":
                {
                    var key = Str(args, "operationKey");
                    var delta = args.TryGetValue("delta", out var d) && d.ValueKind == JsonValueKind.Number ? d.GetInt32() : 0;
                    await using var tx = await connection.BeginTransactionAsync(ct);
                    await using var insert = new NpgsqlCommand("INSERT INTO adjustments (operation_key, sku, delta) VALUES (@k, @s, @d) ON CONFLICT (operation_key) DO NOTHING", connection, tx);
                    insert.Parameters.AddWithValue("k", key);
                    insert.Parameters.AddWithValue("s", Str(args, "item"));
                    insert.Parameters.AddWithValue("d", delta);
                    var fresh = await insert.ExecuteNonQueryAsync(ct) == 1;
                    if (fresh)
                    {
                        await using var update = new NpgsqlCommand("UPDATE items SET quantity = quantity + @d WHERE sku = @s", connection, tx);
                        update.Parameters.AddWithValue("d", delta);
                        update.Parameters.AddWithValue("s", Str(args, "item"));
                        if (await update.ExecuteNonQueryAsync(ct) != 1)
                        {
                            await tx.RollbackAsync(ct);
                            return Error("none", "UNKNOWN_ITEM");
                        }
                    }
                    await using var read = new NpgsqlCommand("SELECT quantity FROM items WHERE sku = @s", connection, tx);
                    read.Parameters.AddWithValue("s", Str(args, "item"));
                    var quantity = (int)(await read.ExecuteScalarAsync(ct))!;
                    await tx.CommitAsync(ct);
                    return Ok(new JsonObject { ["sku"] = Str(args, "item"), ["quantity"] = quantity, ["duplicate"] = !fresh, ["effect"] = "applied" });
                }
                case "get_adjustment_receipt":
                {
                    await using var cmd = new NpgsqlCommand("SELECT count(*) FROM adjustments WHERE operation_key = @k", connection);
                    cmd.Parameters.AddWithValue("k", Str(args, "operationKey"));
                    var found = (long)(await cmd.ExecuteScalarAsync(ct))! > 0;
                    return Ok(new JsonObject { ["received"] = found, ["applied"] = found, ["effect"] = "none" });
                }
                default:
                    throw new McpProtocolException("Unknown tool", McpErrorCode.InvalidParams);
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.InsufficientPrivilege)
        {
            // A read-only credential cannot mutate: the target enforces the credential scope.
            return Error("none", "TARGET_PERMISSION_DENIED");
        }
    };
}).WithHttpTransport(o => o.Stateless = true);

var app = builder.Build();
app.MapSecureMcpHealth();
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/mcp"))
    {
        var claims = new List<Claim>();
        var header = ctx.Request.Headers.Authorization.ToString();
        var presented = header.StartsWith("Bearer ", StringComparison.Ordinal) ? header[7..] : "";
        if (presented.Length > 0 && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(presented), Encoding.UTF8.GetBytes(metadataKey)))
        {
            claims.Add(new Claim(ClaimTypes.Role, "metadata"));
        }
        var target = ctx.Request.Headers["X-Target-Credential"].ToString();
        if (target.Length is > 0 and < 512)
        {
            try
            {
                var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(target));
                if (decoded.Contains(':', StringComparison.Ordinal))
                {
                    claims.Add(new Claim(ClaimTypes.Role, "target"));
                    claims.Add(new Claim("target_credential", decoded));
                }
            }
            catch (FormatException)
            {
                // Malformed header: treated as no credential.
            }
        }
        if (claims.Count == 0)
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "target"));
    }
    await next();
});
app.MapMcp("/mcp");
app.Run();

static string Str(IDictionary<string, JsonElement> args, string name) =>
    args.TryGetValue(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";

static CallToolResult Ok(JsonObject structured) => new()
{
    StructuredContent = JsonSerializer.SerializeToElement(structured),
    Content = [new TextContentBlock { Text = structured.ToJsonString() }],
    IsError = false,
};

static CallToolResult Error(string effect, string code) => new()
{
    StructuredContent = JsonSerializer.SerializeToElement(new JsonObject { ["effect"] = effect, ["errorCode"] = code }),
    Content = [new TextContentBlock { Text = code }],
    IsError = true,
};

static List<Tool> Tools()
{
    static JsonElement Schema(string json) => JsonDocument.Parse(json).RootElement.Clone();
    return
    [
        new Tool { Name = "get_stock", Description = "Read the stock level of one synthetic item.",
            InputSchema = Schema("""{"type":"object","properties":{"item":{"type":"string","minLength":1,"maxLength":40}},"required":["item"],"additionalProperties":false}""") },
        new Tool { Name = "adjust_stock", Description = "Adjust the stock level of one synthetic item. Idempotent per operationKey.",
            InputSchema = Schema("""{"type":"object","properties":{"item":{"type":"string","minLength":1,"maxLength":40},"delta":{"type":"integer","minimum":-1000,"maximum":1000},"operationKey":{"type":"string","minLength":1,"maxLength":64}},"required":["item","delta","operationKey"],"additionalProperties":false}""") },
        new Tool { Name = "get_adjustment_receipt", Description = "Return whether an adjustment operation key was applied.",
            InputSchema = Schema("""{"type":"object","properties":{"operationKey":{"type":"string","minLength":1,"maxLength":64}},"required":["operationKey"],"additionalProperties":false}""") },
    ];
}
