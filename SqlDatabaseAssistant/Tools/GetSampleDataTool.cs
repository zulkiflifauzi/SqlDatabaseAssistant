using System.Data;
using System.Text;
using SqlDatabaseAssistant.Database;
using SqlDatabaseAssistant.Models;

namespace SqlDatabaseAssistant.Tools;

public class GetSampleDataTool : IDatabaseTool
{
    private readonly DatabaseConnectionFactory _connectionFactory;

    public GetSampleDataTool(DatabaseConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public string Name => "get_sample_data";

    public string Description => "Returns a few sample rows from a table to see what the data looks like. Useful for understanding data format and values.";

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

            var limit = 5; // Default to 5 rows
            if (parameters.ContainsKey("limit"))
            {
                if (int.TryParse(parameters["limit"].ToString(), out var parsedLimit))
                {
                    limit = Math.Min(parsedLimit, 20); // Max 20 rows
                }
            }

            using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            using var command = connection.CreateCommand();

            // Use provider-specific LIMIT syntax
            command.CommandText = _connectionFactory.Provider switch
            {
                DatabaseProvider.SqlServer => $"SELECT TOP {limit} * FROM {tableName}",
                _ => $"SELECT * FROM {tableName} LIMIT {limit}"
            };

            var rows = new List<Dictionary<string, object?>>();
            var result = new StringBuilder();
            result.AppendLine($"Sample data from '{tableName}' (first {limit} rows):\n");

            using var reader = await command.ExecuteReaderAsync();

            // Get column names
            var columnNames = new List<string>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                columnNames.Add(reader.GetName(i));
            }

            // Print header
            var header = string.Join(" | ", columnNames.Select(c => c.PadRight(15).Substring(0, 15)));
            result.AppendLine(header);
            result.AppendLine(new string('-', header.Length));

            // Read rows
            int rowCount = 0;
            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object?>();
                var rowValues = new List<string>();

                for (int i = 0; i < reader.FieldCount; i++)
                {
                    var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    row[columnNames[i]] = value;

                    var displayValue = value?.ToString() ?? "NULL";
                    rowValues.Add(displayValue.PadRight(15).Substring(0, 15));
                }

                rows.Add(row);
                result.AppendLine(string.Join(" | ", rowValues));
                rowCount++;
            }

            if (rowCount == 0)
            {
                result.AppendLine("(No data in table)");
            }

            result.AppendLine($"\nTotal rows shown: {rowCount}");

            return ToolResult.CreateSuccess(result.ToString(), new Dictionary<string, object>
            {
                ["table_name"] = tableName,
                ["row_count"] = rowCount,
                ["rows"] = rows
            });
        }
        catch (Exception ex)
        {
            return ToolResult.CreateError($"Error getting sample data: {ex.Message}");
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
                            Description = "The name of the table to get sample data from"
                        },
                        ["limit"] = new PropertyDefinition
                        {
                            Type = "integer",
                            Description = "Number of rows to return (default: 5, max: 20)"
                        }
                    },
                    Required = new List<string> { "table_name" }
                }
            }
        };
    }
}
