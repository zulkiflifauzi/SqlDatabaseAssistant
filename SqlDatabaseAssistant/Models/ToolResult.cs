namespace SqlDatabaseAssistant.Models;

public class ToolResult
{
    public bool Success { get; set; }
    public string? Data { get; set; }
    public string? Error { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }

    public static ToolResult CreateSuccess(string data, Dictionary<string, object>? metadata = null)
    {
        return new ToolResult
        {
            Success = true,
            Data = data,
            Metadata = metadata
        };
    }

    public static ToolResult CreateError(string error)
    {
        return new ToolResult
        {
            Success = false,
            Error = error
        };
    }
}
