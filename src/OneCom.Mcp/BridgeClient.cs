using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OneCom.Mcp;

public interface IBridgeClient
{
    Task<JsonNode> CallAsync(string action, JsonObject args, CancellationToken ct);
}

/// <summary>Calls the PHP bridge (bridge/bridge.php) over HTTPS with a bearer token.</summary>
public sealed class BridgeClient(HttpClient http, OneComOptions o) : IBridgeClient
{
    public async Task<JsonNode> CallAsync(string action, JsonObject args, CancellationToken ct)
    {
        if (o.BridgeUrl is null || o.BridgeToken is null)
            throw new InvalidOperationException("ONECOM_BRIDGE_URL and ONECOM_BRIDGE_TOKEN must be set to use database tools.");
        var body = new JsonObject { ["action"] = action, ["args"] = args };
        using var req = new HttpRequestMessage(HttpMethod.Post, o.BridgeUrl) { Content = JsonContent.Create(body) };
        req.Headers.Add("X-Bridge-Token", o.BridgeToken);
        using var res = await http.SendAsync(req, ct);
        var text = await res.Content.ReadAsStringAsync(ct);
        JsonNode? json = null;
        try { json = JsonNode.Parse(text); } catch (JsonException) { }
        if (!res.IsSuccessStatusCode || json is null)
        {
            var msg = json?["error"]?.GetValue<string>() ?? $"HTTP {(int)res.StatusCode}";
            throw new InvalidOperationException($"Bridge error: {msg}");
        }
        return json["result"] ?? new JsonObject();
    }
}
