using System.ComponentModel;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace OneCom.Mcp.Tools;

/// <summary>MySQL access via the PHP bridge (one.com does not allow remote MySQL connections).</summary>
[McpServerToolType]
public sealed class DbTools(IBridgeClient bridge, OneComOptions o)
{
    private static JsonArray ToParams(string[]? p)
    {
        var a = new JsonArray();
        foreach (var s in p ?? []) a.Add(s);
        return a;
    }

    [McpServerTool(Name = "db_list_tables", ReadOnly = true), Description("List tables in the database.")]
    public async Task<string> ListTables(CancellationToken ct = default)
        => (await bridge.CallAsync("list_tables", new JsonObject(), ct)).ToJsonString();

    [McpServerTool(Name = "db_describe_table", ReadOnly = true), Description("Show columns of a table.")]
    public async Task<string> Describe(string table, CancellationToken ct = default)
        => (await bridge.CallAsync("describe_table", new JsonObject { ["table"] = table }, ct)).ToJsonString();

    [McpServerTool(Name = "db_query", ReadOnly = true), Description("Run a single read-only SELECT/SHOW/DESCRIBE/EXPLAIN. Use ? placeholders and pass values in parameters; never concatenate values into sql.")]
    public async Task<string> Query(string sql, string[]? parameters = null, CancellationToken ct = default)
        => (await bridge.CallAsync("query", new JsonObject { ["sql"] = sql, ["params"] = ToParams(parameters) }, ct)).ToJsonString();

    [McpServerTool(Name = "db_execute", Destructive = true), Description("Run a single INSERT/UPDATE/DELETE/DDL statement with ? placeholders. Disabled in read-only mode (also enforced by the bridge).")]
    public async Task<string> Execute(string sql, string[]? parameters = null, CancellationToken ct = default)
    {
        if (o.ReadOnly) throw new InvalidOperationException("Server is in read-only mode (set ONECOM_READONLY=false to allow writes).");
        return (await bridge.CallAsync("execute", new JsonObject { ["sql"] = sql, ["params"] = ToParams(parameters) }, ct)).ToJsonString();
    }
}
