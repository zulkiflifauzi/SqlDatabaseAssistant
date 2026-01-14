namespace SqlDatabaseAssistant.Models;

public class AgentMessage
{
    public string Role { get; set; } = string.Empty; // "user", "assistant", "tool"
    public string? Content { get; set; }
    public string? ToolCallId { get; set; }
    public string? ToolName { get; set; }
    public List<ToolCall>? ToolCalls { get; set; }
}

public class ToolCall
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
}
