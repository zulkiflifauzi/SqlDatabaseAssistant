using System.Data;
using System.Text;
using SqlDatabaseAssistant.Agent;
using SqlDatabaseAssistant.Database;
using SqlDatabaseAssistant.Models;

namespace SqlDatabaseAssistant.Tools;

public class ExecuteQueryTool : IDatabaseTool
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private const int DefaultMaxRows = 100;

    public ExecuteQueryTool(DatabaseConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public string Name => "execute_query";

    public string Description => "Executes a SELECT query against the database and returns the results. Only SELECT queries are allowed for safety. Use this to retrieve specific data based on conditions, perform aggregations, or answer analytical questions.";

    public async Task<ToolResult> ExecuteAsync(Dictionary<string, object> parameters)
    {
        try
        {
            if (!parameters.ContainsKey("query"))
            {
                return ToolResult.CreateError("Missing required parameter: query");
            }

            var query = parameters["query"].ToString() ?? "";
            if (string.IsNullOrWhiteSpace(query))
            {
                return ToolResult.CreateError("Query cannot be empty");
            }

            // Validate query for safety
            var (isValid, errorMessage) = QueryValidator.ValidateQuery(query);
            if (!isValid)
            {
                return ToolResult.CreateError($"Query validation failed: {errorMessage}");
            }

            // Enforce row limit for non-SQL Server databases
            var maxRows = DefaultMaxRows;
            if (parameters.ContainsKey("max_rows"))
            {
                if (int.TryParse(parameters["max_rows"].ToString(), out var parsedMax))
                {
                    maxRows = Math.Min(parsedMax, 1000); // Hard cap at 1000 rows
                }
            }

            // Only add LIMIT for databases that support it (not SQL Server)
            if (_connectionFactory.Provider != DatabaseProvider.SqlServer)
            {
                query = QueryValidator.EnforceRowLimit(query, maxRows);
            }

            using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync();

            using var command = connection.CreateCommand();
            command.CommandText = query;
            command.CommandTimeout = 30; // 30 second timeout

            var rows = new List<Dictionary<string, object?>>();
            var result = new StringBuilder();
            result.AppendLine("Query Results:\n");

            using var reader = await command.ExecuteReaderAsync();

            // Get column names
            var columnNames = new List<string>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                columnNames.Add(reader.GetName(i));
            }

            // Calculate column widths for formatting
            var columnWidths = columnNames.Select(c => Math.Min(c.Length, 20)).ToList();

            // Print header
            var header = string.Join(" | ", columnNames.Select((c, i) =>
                c.PadRight(columnWidths[i]).Substring(0, columnWidths[i])));
            result.AppendLine(header);
            result.AppendLine(new string('-', header.Length));

            // Read rows
            int rowCount = 0;
            while (await reader.ReadAsync() && rowCount < maxRows)
            {
                var row = new Dictionary<string, object?>();
                var rowValues = new List<string>();

                for (int i = 0; i < reader.FieldCount; i++)
                {
                    var value = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    row[columnNames[i]] = value;

                    var displayValue = value?.ToString() ?? "NULL";
                    rowValues.Add(displayValue.PadRight(columnWidths[i]).Substring(0, columnWidths[i]));
                }

                rows.Add(row);
                result.AppendLine(string.Join(" | ", rowValues));
                rowCount++;
            }

            result.AppendLine($"\nTotal rows returned: {rowCount}");

            if (rowCount == 0)
            {
                result.AppendLine("(Query returned no results)");
            }

            return ToolResult.CreateSuccess(result.ToString(), new Dictionary<string, object>
            {
                ["row_count"] = rowCount,
                ["column_count"] = columnNames.Count,
                ["columns"] = columnNames,
                ["rows"] = rows
            });
        }
        catch (Exception ex)
        {
            return ToolResult.CreateError($"Error executing query: {ex.Message}");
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
                        ["query"] = new PropertyDefinition
                        {
                            Type = "string",
                            Description = "The SELECT query to execute. Only SELECT statements are allowed."
                        },
                        ["max_rows"] = new PropertyDefinition
                        {
                            Type = "integer",
                            Description = "Maximum number of rows to return (default: 100, max: 1000)"
                        }
                    },
                    Required = new List<string> { "query" }
                }
            }
        };
    }
}
