// The immutable operation intent (binding format version 1).
// Governance builds it once, before policy, review and authority; the Broker rebuilds the canonical
// form independently and compares digests before any protected dispatch. Approval and execution
// authority are bound to this digest, so changing any field below requires a brand-new intent.
using System.Text.Json.Nodes;
using SecureMcp.Contracts.Canonical;

namespace SecureMcp.Contracts.Intent;

public sealed record IntentCapability(string ToolId, string ExposedName, int ContractRevision, string ContractDigest);

public sealed record IntentRoute(string ServerId, string UpstreamTool, string CredentialProfileId);

public sealed record IntentTarget(string ResourceId, string Environment, string Criticality);

public sealed record IntentInitiator(string Issuer, string Subject, string ClientId, string? DelegationId);

public sealed record OperationIntentV1(
    Guid InvocationId,
    IntentCapability Capability,
    IntentRoute Route,
    IntentTarget Target,
    JsonObject Arguments,
    JsonObject UpstreamArguments,
    IntentInitiator Initiator)
{
    public const int BindingVersion = 1;

    // Builds the JSON object that is canonicalized and hashed. Property names are part of the contract.
    public JsonObject ToCanonicalNode() => new()
    {
        ["bindingVersion"] = BindingVersion,
        ["invocationId"] = InvocationId.ToString("D"),
        ["capability"] = new JsonObject
        {
            ["toolId"] = Capability.ToolId,
            ["exposedName"] = Capability.ExposedName,
            ["contractRevision"] = Capability.ContractRevision,
            ["contractDigest"] = Capability.ContractDigest,
        },
        ["route"] = new JsonObject
        {
            ["serverId"] = Route.ServerId,
            ["upstreamTool"] = Route.UpstreamTool,
            ["credentialProfileId"] = Route.CredentialProfileId,
        },
        ["target"] = new JsonObject
        {
            ["resourceId"] = Target.ResourceId,
            ["environment"] = Target.Environment,
            ["criticality"] = Target.Criticality,
        },
        ["arguments"] = Arguments.DeepClone(),
        ["upstreamArguments"] = UpstreamArguments.DeepClone(),
        ["initiator"] = new JsonObject
        {
            ["issuer"] = Initiator.Issuer,
            ["subject"] = Initiator.Subject,
            ["clientId"] = Initiator.ClientId,
            ["delegationId"] = Initiator.DelegationId,
        },
    };

    public string ComputeDigest() => CanonicalJson.Sha256Digest(ToCanonicalNode());

    // Rebuilds an intent from its canonical JSON form; used by the Broker when it receives the bound intent.
    public static OperationIntentV1 FromCanonicalNode(JsonObject node)
    {
        if ((int?)node["bindingVersion"] != BindingVersion)
        {
            throw new CanonicalizationException("Unsupported intent binding version.");
        }
        var cap = node["capability"]!.AsObject();
        var route = node["route"]!.AsObject();
        var target = node["target"]!.AsObject();
        var init = node["initiator"]!.AsObject();
        return new OperationIntentV1(
            Guid.Parse((string)node["invocationId"]!),
            new IntentCapability((string)cap["toolId"]!, (string)cap["exposedName"]!, (int)cap["contractRevision"]!, (string)cap["contractDigest"]!),
            new IntentRoute((string)route["serverId"]!, (string)route["upstreamTool"]!, (string)route["credentialProfileId"]!),
            new IntentTarget((string)target["resourceId"]!, (string)target["environment"]!, (string)target["criticality"]!),
            node["arguments"]!.AsObject().DeepClone().AsObject(),
            node["upstreamArguments"]!.AsObject().DeepClone().AsObject(),
            new IntentInitiator((string)init["issuer"]!, (string)init["subject"]!, (string)init["clientId"]!, (string?)init["delegationId"]));
    }
}
