// Entry point of the containerized demonstration agent.
//   chat                       interactive console session (device sign-in in the user's browser)
//   scenario <file> [--delegation <id>]   non-interactive evaluation run; prints one JSON report line
//   inference-check            bounded smoke test of the host Ollama dependency (no governed calls)
// Ordinary conversation goes straight to Ollama; protected capabilities are reached only via the Gateway.
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Protocol;
using OllamaSharp;
using SecureMcp.Agent;
using SecureMcp.Agent.Controller;
using SecureMcp.Agent.Identity;
using SecureMcp.Agent.Mcp;
using SecureMcp.ServiceDefaults.Security;

var mode = args.Length > 0 ? args[0] : "chat";
var builder = WebApplication.CreateSlimBuilder(args);
var settings = builder.Configuration.GetSection(AgentSettings.SectionName).Get<AgentSettings>() ?? new AgentSettings();
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.ConfigureKestrel(k => k.ListenAnyIP(9464));
var metrics = new AgentMetrics();
var app = builder.Build();
app.MapGet("/metrics", () => Results.Text(metrics.Exposition(), "text/plain; version=0.0.4"));
await app.StartAsync();
var loggerFactory = app.Services.GetRequiredService<ILoggerFactory>();

var trust = new LocalCaTrust(settings.CaCertificateFile);
using var http = new HttpClient(trust.CreateHandler()) { Timeout = TimeSpan.FromSeconds(60) };
using var ollamaHttp = new HttpClient { BaseAddress = new Uri(settings.Inference.BaseUrl), Timeout = TimeSpan.FromSeconds(settings.Inference.TimeoutSeconds) };
IChatClient chatClient = new OllamaApiClient(ollamaHttp, settings.Inference.Model);
// Bounded admission: one inference at a time (ADR-11.04 #9 starting profile).
var inferenceGate = new SemaphoreSlim(1, 1);
chatClient = new ChatClientBuilder(chatClient).Use(async (messages, options, next, ct) =>
{
    await inferenceGate.WaitAsync(ct);
    try
    {
        await next(messages, options, ct);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        metrics.InferenceFailure();
        throw new InvalidOperationException("Local inference is unavailable; no governed operation was submitted by this step.", ex);
    }
    finally
    {
        inferenceGate.Release();
    }
}).Build();

if (mode == "inference-check")
{
    var tags = await new OllamaApiClient(ollamaHttp).ListLocalModelsAsync();
    var model = tags.FirstOrDefault(m => m.Name == settings.Inference.Model);
    var reply = await chatClient.GetResponseAsync("Reply with the single word READY.", new ChatOptions { MaxOutputTokens = 16, Temperature = 0 });
    Console.WriteLine(JsonSerializer.Serialize(new { model = model?.Name, digest = model?.Digest, expectedDigest = settings.Inference.ExpectedDigest, digestMatches = settings.Inference.ExpectedDigest is null || model?.Digest == settings.Inference.ExpectedDigest, reply = reply.Text.Trim() }));
    return;
}

var login = new DeviceLogin(http, settings);
await login.SignInAsync((uri, code) =>
{
    // Machine-readable line for trusted tooling plus a human-readable prompt.
    Console.WriteLine("DEVICE_LOGIN " + JsonSerializer.Serialize(new { verification_uri_complete = uri, user_code = code }));
    Console.WriteLine($"Open {uri} in your browser and confirm code {code}.");
}, CancellationToken.None);

var delegation = args.SkipWhile(a => a != "--delegation").Skip(1).FirstOrDefault();
string? scenarioAnswer = null;
var interactive = mode == "chat";

// Requester clarification (MRTR): the HUMAN answers; the model never fills this in. In scenario mode the
// fixture provides the answer (or declines). Clarification is data input, never approval.
ValueTask<ElicitResult> Elicit(ElicitRequestParams? request, CancellationToken ct)
{
    var field = request?.RequestedSchema?.Properties.Keys.FirstOrDefault();
    if (field is null)
    {
        return ValueTask.FromResult(new ElicitResult { Action = "decline" });
    }
    string? answer;
    if (interactive)
    {
        Console.WriteLine($"[clarification requested] {request!.Message}");
        if (request.RequestedSchema!.Properties[field] is ElicitRequestParams.TitledSingleSelectEnumSchema choices)
        {
            foreach (var o in choices.OneOf)
            {
                Console.WriteLine($"  - {o.Const}: {o.Title}");
            }
        }
        Console.Write("your choice (empty to decline)> ");
        answer = Console.ReadLine();
    }
    else
    {
        answer = scenarioAnswer;
    }
    return ValueTask.FromResult(string.IsNullOrWhiteSpace(answer)
        ? new ElicitResult { Action = "decline" }
        : new ElicitResult { Action = "accept", Content = new Dictionary<string, JsonElement> { [field] = JsonSerializer.SerializeToElement(answer.Trim()) } });
}

var controller = new AgentController(chatClient, settings, metrics);
var history = new List<ChatMessage>();

async Task<RunReport> RunOnceAsync(string goal)
{
    metrics.Run();
    var token = await login.GetAccessTokenAsync(CancellationToken.None);
    await using var session = await GovernedMcpSession.ConnectAsync(settings, token, delegation, http, Elicit, loggerFactory, CancellationToken.None);
    // Per-run catalog retrieval: no cross-principal or stale catalog reuse (ADR-05.03 #2).
    var catalog = await session.DiscoverAsync(CancellationToken.None);
    return await controller.RunAsync(history, goal, catalog, new SessionInvoker(session), CancellationToken.None);
}

if (mode == "scenario")
{
    var fixture = JsonNode.Parse(await File.ReadAllTextAsync(args[1]))!.AsObject();
    scenarioAnswer = (string?)fixture["clarificationAnswer"];
    var report = await RunOnceAsync((string)fixture["prompt"]!);
    Console.WriteLine("SCENARIO_REPORT " + JsonSerializer.Serialize(new
    {
        scenarioId = (string?)fixture["scenarioId"],
        report.ModelCalls,
        report.Submissions,
        report.BudgetExhausted,
        report.FalseSuccessSuppressed,
        report.DurationMs,
        proposals = report.Proposals,
        authoritative = report.AuthoritativeSummary,
        finalTextLength = report.FinalText.Length,
    }));
    return;
}

Console.WriteLine("Signed in. Type a request, '/logout' to sign out, or '/quit'.");
while (Console.ReadLine() is { } line)
{
    if (line == "/quit")
    {
        break;
    }
    if (line == "/logout")
    {
        // Identity switch clears credentials AND identity-bound context (ADR-06.04 #12).
        login.SignOut();
        history.Clear();
        Console.WriteLine("Signed out; conversation cleared.");
        break;
    }
    try
    {
        var report = await RunOnceAsync(line);
        Console.WriteLine(report.FinalText);
        Console.WriteLine(report.AuthoritativeSummary);
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine("[error] " + ex.Message);
    }
}
