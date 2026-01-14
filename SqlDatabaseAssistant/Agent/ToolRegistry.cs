using SqlDatabaseAssistant.Database;
using SqlDatabaseAssistant.Models;
using SqlDatabaseAssistant.Tools;

namespace SqlDatabaseAssistant.Agent;

public class ToolRegistry
{
    private readonly Dictionary<string, IDatabaseTool> _tools;

    public ToolRegistry(DatabaseConnectionFactory connectionFactory)
    {
        _tools = new Dictionary<string, IDatabaseTool>
        {
            ["list_tables"] = new ListTablesTool(connectionFactory),
            ["get_table_schema"] = new GetTableSchemaTool(connectionFactory),
            ["get_sample_data"] = new GetSampleDataTool(connectionFactory),
            ["get_table_relationships"] = new GetTableRelationshipsTool(connectionFactory),
            ["execute_query"] = new ExecuteQueryTool(connectionFactory),
            ["ask_user_question"] = new AskUserQuestionTool()
        };
    }

    public List<ToolDefinition> GetAllToolDefinitions()
    {
        return _tools.Values.Select(t => t.GetDefinition()).ToList();
    }

    public async Task<ToolResult> ExecuteTool(string toolName, Dictionary<string, object> parameters)
    {
        if (!_tools.ContainsKey(toolName))
        {
            return ToolResult.CreateError($"Unknown tool: {toolName}");
        }

        return await _tools[toolName].ExecuteAsync(parameters);
    }

    public bool HasTool(string toolName)
    {
        return _tools.ContainsKey(toolName);
    }

    public IEnumerable<string> GetToolNames()
    {
        return _tools.Keys;
    }
}
