using System.Text.Json.Nodes;
using Microsoft.IdentityModel.Tokens;

namespace Servicelogg.IntegrationTests;

public static class TokenTampering
{
    // The token with another role in the payload and the old signature, as an attacker without the key can make it.
    public static string WithRole(string token, string role)
    {
        var parts = token.Split('.');
        var payload = JsonNode.Parse(Base64UrlEncoder.Decode(parts[1]))!.AsObject();
        payload["role"] = role;
        parts[1] = Base64UrlEncoder.Encode(payload.ToJsonString());
        return string.Join('.', parts);
    }
}
