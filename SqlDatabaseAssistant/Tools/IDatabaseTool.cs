using SqlDatabaseAssistant.Models;

namespace SqlDatabaseAssistant.Tools;

public interface IDatabaseTool
{
    string Name { get; }
    string Description { get; }
    Task<ToolResult> ExecuteAsync(Dictionary<string, object> parameters);
    ToolDefinition GetDefinition();
}
