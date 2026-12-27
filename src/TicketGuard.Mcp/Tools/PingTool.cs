using System.ComponentModel;
using ModelContextProtocol.Server;

namespace TicketGuard.Mcp.Tools;

[McpServerToolType]
public static class PingTool
{
    [McpServerTool, Description("Checks that the TicketGuard server is running.")]
    public static string Ping() => "pong from TicketGuard";
}