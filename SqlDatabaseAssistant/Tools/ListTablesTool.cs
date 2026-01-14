using System.Data;
using System.Text;
using System.Text.Json;
using SqlDatabaseAssistant.Database;
using SqlDatabaseAssistant.Models;

namespace SqlDatabaseAssistant.Tools;

public class ListTablesTool : IDatabaseTool
{
    private readonly DatabaseConnectionFactory _connectionFactory;

    public ListTablesTool(DatabaseConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public string Name => "list_tables";

    public string Description => "Lists all tables and views in the database. Use this to discover what data is available.";

    public async Task<ToolResult> ExecuteAsync(Dictionary<string, object> parameters)
    {
        try
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = _connectionFactory.GetListTablesQuery();

            var tables = new List<Dictionary<string, string>>();

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tables.Add(new Dictionary<string, string>
                {
                    ["name"] = reader["TABLE_NAME"].ToString() ?? "",
                    ["type"] = reader["TABLE_TYPE"].ToString() ?? ""
                });
            }

            var result = new StringBuilder();
            result.AppendLine($"Found {tables.Count} tables/views:\n");

            foreach (var table in tables)
            {
                result.AppendLine($"- {table["name"]} ({table["type"]})");
            }

            return ToolResult.CreateSuccess(result.ToString(), new Dictionary<string, object>
            {
                ["count"] = tables.Count,
                ["tables"] = tables
            });
        }
        catch (Exception ex)
        {
            return ToolResult.CreateError($"Error listing tables: {ex.Message}");
        }
    }

    public ToolDefinition GetDefinition()
    {
        return new ToolDefinition
        {
            Type = "function",
            Function = new FunctionDefinition
            {
                Name = Name,
                Description = Description,
                Parameters = new FunctionParameters
                {
                    Type = "object",
                    Properties = new Dictionary<string, PropertyDefinition>(),
                    Required = new List<string>()
                }
            }
        };
    }
}
