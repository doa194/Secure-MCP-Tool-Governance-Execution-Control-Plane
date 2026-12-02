// Bounded, platform-owned, read-only informational resources (ADR-04.04). Content is embedded,
// reviewed and non-secret; URIs resolve only through this fixed mapping (no files, URLs or upstream
// servers). Each read is authorized again: having seen a URI in a listing is not read permission.
using System.Reflection;
using SecureMcp.Contracts.V1;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Governance.Modules.Resources;

public sealed class PlatformResources
{
    private sealed record Doc(string Uri, string Name, string Description, string ResourceName, string RequiredRole);

    private static readonly Doc[] Docs =
    [
        new("governance://docs/tool-usage", "Governed tool usage", "How governed tools, approvals and delegation work for requesters.", "tool-usage.md", "requester"),
        new("governance://docs/execution-outcomes", "Execution outcomes", "Meaning of completed, failed, pending, cancelled and uncertain outcomes.", "execution-outcomes.md", "requester"),
    ];

    public IReadOnlyList<ExposedResource> ListFor(VerifiedPrincipal subject) =>
        Docs.Where(d => subject.IsHuman && subject.Roles.Contains(d.RequiredRole)).Select(d => new ExposedResource(d.Uri, d.Name, d.Description, "text/markdown")).ToList();

    public ResourceReadResponse Read(VerifiedPrincipal subject, string uri)
    {
        var doc = Docs.FirstOrDefault(d => string.Equals(d.Uri, uri, StringComparison.Ordinal));
        // Unknown and unauthorized URIs produce the same answer, so no restricted metadata is disclosed.
        if (doc is null || !subject.IsHuman || !subject.Roles.Contains(doc.RequiredRole))
        {
            return new ResourceReadResponse(GovernedOutcome.Denied, uri, null, null);
        }
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"SecureMcp.Governance.Modules.Resources.Documents.{doc.ResourceName}")
            ?? throw new InvalidOperationException("Embedded resource missing.");
        using var reader = new StreamReader(stream);
        return new ResourceReadResponse(GovernedOutcome.Completed, doc.Uri, "text/markdown", reader.ReadToEnd());
    }
}
