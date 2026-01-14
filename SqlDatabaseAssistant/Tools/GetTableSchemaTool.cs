using System.Data;
using System.Text;
using System.Text.Json;
using SqlDatabaseAssistant.Database;
using SqlDatabaseAssistant.Models;

namespace SqlDatabaseAssistant.Tools;

public class GetTableSchemaTool : IDatabaseTool
{
    private readonly DatabaseConnectionFactory _connectionFactory;

    public GetTableSchemaTool(DatabaseConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public string Name => "get_table_schema";

    public string Description => "Gets the schema (structure) of a specific table including column names, data types, and constraints. Use this to understand how data is organized in a table.";

    public async Task<ToolResult> ExecuteAsync(Dictionary<string, object> parameters)
    {
        try
        {
            if (!parameters.ContainsKey("table_name"))
            {
                return ToolResult.CreateError("Missing required parameter: table_name");
            }

            var tableName = parameters["table_name"].ToString() ?? "";
            if (string.IsNullOrWhiteSpace(tableName))
            {
                return ToolResult.CreateError("table_name cannot be empty");
            }

            using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = _connectionFactory.GetTableSchemaQuery(tableName);

            var columns = new List<ColumnInfo>();
            var result = new StringBuilder();
            result.AppendLine($"Schema for table '{tableName}':\n");

            using var reader = await command.ExecuteReaderAsync();

            if (_connectionFactory.Provider == DatabaseProvider.SQLite)
            {
                // SQLite PRAGMA returns different column structure
                while (await reader.ReadAsync())
                {
                    var columnInfo = new ColumnInfo
                    {
                        ColumnName = reader["name"].ToString() ?? "",
                        DataType = reader["type"].ToString() ?? "",
                        IsNullable = reader["notnull"].ToString() == "0",
                        IsPrimaryKey = reader["pk"].ToString() != "0"
                    };
                    columns.Add(columnInfo);
                }
            }
            else
            {
                // Standard INFORMATION_SCHEMA format
                while (await reader.ReadAsync())
                {
                    var columnInfo = new ColumnInfo
                    {
                        ColumnName = reader[0].ToString() ?? "",
                        DataType = reader[1].ToString() ?? "",
                        IsNullable = reader[2].ToString()?.ToUpper() == "YES" || reader[2].ToString()?.ToLower() == "true",
                        IsPrimaryKey = reader[3].ToString() == "1" || reader[3].ToString()?.ToLower() == "true",
                        IsForeignKey = reader.FieldCount > 4 && (reader[4].ToString() == "1" || reader[4].ToString()?.ToLower() == "true"),
                        ForeignKeyTable = reader.FieldCount > 5 ? reader[5].ToString() : null
                    };
                    columns.Add(columnInfo);
                }
            }

            if (columns.Count == 0)
            {
                return ToolResult.CreateError($"Table '{tableName}' not found or has no columns");
            }

            result.AppendLine($"{"Column",-30} {"Type",-20} {"Nullable",-10} {"PK",-5} {"FK",-5}");
            result.AppendLine(new string('-', 75));

            foreach (var col in columns)
            {
                result.AppendLine($"{col.ColumnName,-30} {col.DataType,-20} {(col.IsNullable ? "YES" : "NO"),-10} {(col.IsPrimaryKey ? "YES" : ""),-5} {(col.IsForeignKey ? "YES" : ""),-5}");
                if (col.IsForeignKey && !string.IsNullOrEmpty(col.ForeignKeyTable))
                {
                    result.AppendLine($"  └─> References: {col.ForeignKeyTable}");
                }
            }

            return ToolResult.CreateSuccess(result.ToString(), new Dictionary<string, object>
            {
                ["table_name"] = tableName,
                ["column_count"] = columns.Count,
                ["columns"] = columns
            });
        }
        catch (Exception ex)
        {
            return ToolResult.CreateError($"Error getting table schema: {ex.Message}");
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
                    Properties = new Dictionary<string, PropertyDefinition>
                    {
                        ["table_name"] = new PropertyDefinition
                        {
                            Type = "string",
                            Description = "The name of the table to get the schema for"
                        }
                    },
                    Required = new List<string> { "table_name" }
                }
            }
        };
    }
}
