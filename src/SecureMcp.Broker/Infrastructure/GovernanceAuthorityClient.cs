// Client for Governance's authority owner contracts (resolve, conditional consumption, dispatch
// commitment). The Broker never touches Governance tables; it can only ask the owner to perform the
// atomic transition. A lost response is reported as "unknown" so the caller resolves it by retrying the
// SAME idempotent request (same authority, execution and attempt ids), never by issuing a new one.
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SecureMcp.Contracts.V1;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Broker.Infrastructure;

public sealed class GovernanceAuthorityClient(HttpClient http, WorkloadTokenClient tokens, BrokerSettings settings, ILogger<GovernanceAuthorityClient> logger)
{
    public Task<(bool Ok, AuthorityResolution? Value)> ResolveAsync(AuthorityResolveRequest request, CancellationToken ct) =>
        PostAsync<AuthorityResolution>(ContractRoutes.AuthorityResolve, request, ct);

    public Task<(bool Ok, AuthorityConsumeResponse? Value)> ConsumeAsync(AuthorityConsumeRequest request, CancellationToken ct) =>
        PostAsync<AuthorityConsumeResponse>(ContractRoutes.AuthorityConsume, request, ct);

    public Task<(bool Ok, DispatchCommitmentResponse? Value)> CommitAsync(DispatchCommitmentRequest request, CancellationToken ct) =>
        PostAsync<DispatchCommitmentResponse>(ContractRoutes.DispatchCommitment, request, ct);

    private async Task<(bool, T?)> PostAsync<T>(string path, object body, CancellationToken ct) where T : class
    {
        try
        {
            var token = await tokens.GetTokenAsync(settings.GovernanceScope, ct);
            using var request = new HttpRequestMessage(HttpMethod.Post, settings.GovernanceBaseUrl.TrimEnd('/') + path) { Content = JsonContent.Create(body, body.GetType()) };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(10));
            using var response = await http.SendAsync(request, cts.Token);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return (true, null);
            }
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Governance contract {Path} returned {Status}", path, (int)response.StatusCode);
                return (false, null);
            }
            return (true, await response.Content.ReadFromJsonAsync<T>(cts.Token));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or WorkloadTokenException)
        {
            if (ct.IsCancellationRequested)
            {
                throw;
            }
            logger.LogWarning("Governance contract {Path} unavailable: {ErrorType}", path, ex.GetType().Name);
            return (false, null);
        }
    }
}
