using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OneCom.Mcp;

var builder = Host.CreateApplicationBuilder(args);
// stdout is the MCP channel, so logs go to stderr.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(c => c.LogToStandardErrorThreshold = LogLevel.Trace);

var options = OneComOptions.FromEnvironment();
builder.Services.AddSingleton(options);
if (options.Protocol == "sftp") builder.Services.AddSingleton<IFtpService, SftpService>();
else builder.Services.AddSingleton<IFtpService, FtpService>();
builder.Services.AddHttpClient<IBridgeClient, BridgeClient>(c => c.Timeout = TimeSpan.FromSeconds(30));
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();
