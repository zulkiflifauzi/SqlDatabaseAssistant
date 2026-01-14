using System.Data;
using System.Text;
using SqlDatabaseAssistant.Database;
using SqlDatabaseAssistant.Models;

namespace SqlDatabaseAssistant.Tools;

public class GetTableRelationshipsTool : IDatabaseTool
{
    private readonly DatabaseConnectionFactory _connectionFactory;

    public GetTableRelationshipsTool(DatabaseConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public string Name => "get_table_relationships";

    public string Description => "Shows foreign key relationships between tables. Use this to understand how tables are connected and to write JOIN queries.";

    public async Task<ToolResult> ExecuteAsync(Dictionary<string, object> parameters)
    {
        try
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            var relationships = new List<TableRelationship>();
            var result = new StringBuilder();
            result.AppendLine("Table Relationships (Foreign Keys):\n");

            if (_connectionFactory.Provider == DatabaseProvider.SQLite)
            {
                // SQLite requires special handling - need to check PRAGMA for each table
                using var tablesCommand = connection.CreateCommand();
                tablesCommand.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'";

                using var tablesReader = await tablesCommand.ExecuteReaderAsync();
                var tableNames = new List<string>();

                while (await tablesReader.ReadAsync())
                {
                    tableNames.Add(tablesReader["name"].ToString() ?? "");
                }
                tablesReader.Close();

                // Check foreign keys for each table
                foreach (var tableName in tableNames)
                {
                    using var fkCommand = connection.CreateCommand();
                    fkCommand.CommandText = $"PRAGMA foreign_key_list({tableName})";

                    using var fkReader = await fkCommand.ExecuteReaderAsync();
                    while (await fkReader.ReadAsync())
                    {
                        relationships.Add(new TableRelationship
                        {
                            FromTable = tableName,
                            FromColumn = fkReader["from"].ToString() ?? "",
                            ToTable = fkReader["table"].ToString() ?? "",
                            ToColumn = fkReader["to"].ToString() ?? ""
                        });
                    }
                }
            }
            else
            {
                // Use standard query for other databases
                using var command = connection.CreateCommand();
                command.CommandText = _connectionFactory.GetRelationshipsQuery();

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    relationships.Add(new TableRelationship
                    {
                        FromTable = reader["FROM_TABLE"].ToString() ?? "",
                        FromColumn = reader["FROM_COLUMN"].ToString() ?? "",
                        ToTable = reader["TO_TABLE"].ToString() ?? "",
                        ToColumn = reader["TO_COLUMN"].ToString() ?? ""
                    });
                }
            }

            if (relationships.Count == 0)
            {
                result.AppendLine("No foreign key relationships found in the database.");
            }
            else
            {
                result.AppendLine($"Found {relationships.Count} relationship(s):\n");

                foreach (var rel in relationships)
                {
                    result.AppendLine($"  {rel.FromTable}.{rel.FromColumn} --> {rel.ToTable}.{rel.ToColumn}");
                }

                // Group by table for easier understanding
                result.AppendLine("\nGrouped by table:");
                var grouped = relationships.GroupBy(r => r.FromTable);
                foreach (var group in grouped)
                {
                    result.AppendLine($"\n  {group.Key}:");
                    foreach (var rel in group)
                    {
                        result.AppendLine($"    {rel.FromColumn} references {rel.ToTable}.{rel.ToColumn}");
                    }
                }
            }

            return ToolResult.CreateSuccess(result.ToString(), new Dictionary<string, object>
            {
                ["relationship_count"] = relationships.Count,
                ["relationships"] = relationships
            });
        }
        catch (Exception ex)
        {
            return ToolResult.CreateError($"Error getting table relationships: {ex.Message}");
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
