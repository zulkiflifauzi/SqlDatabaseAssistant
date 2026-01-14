using System.Text.RegularExpressions;

namespace SqlDatabaseAssistant.Agent;

public class QueryValidator
{
    private static readonly string[] DangerousKeywords = new[]
    {
        "DROP", "DELETE", "INSERT", "UPDATE", "ALTER", "CREATE",
        "TRUNCATE", "EXEC", "EXECUTE", "GRANT", "REVOKE"
    };

    public static (bool IsValid, string? ErrorMessage) ValidateQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return (false, "Query cannot be empty");
        }

        // Remove comments and normalize whitespace
        var normalizedQuery = RemoveComments(query).Trim();

        // Check if it starts with SELECT (allowing CTEs with WITH clause)
        var startsWithSelect = Regex.IsMatch(normalizedQuery, @"^\s*(WITH|SELECT)\s+", RegexOptions.IgnoreCase);

        if (!startsWithSelect)
        {
            return (false, "Only SELECT queries are allowed. Query must start with SELECT or WITH (for CTEs).");
        }

        // Check for dangerous keywords
        foreach (var keyword in DangerousKeywords)
        {
            // Use word boundary to avoid false positives (e.g., "description" contains "desc")
            if (Regex.IsMatch(normalizedQuery, $@"\b{keyword}\b", RegexOptions.IgnoreCase))
            {
                return (false, $"Query contains forbidden keyword: {keyword}. Only SELECT queries are allowed.");
            }
        }

        // Check for semicolon followed by more SQL (SQL injection attempt)
        var semicolonPattern = @";\s*\w+";
        if (Regex.IsMatch(normalizedQuery, semicolonPattern, RegexOptions.IgnoreCase))
        {
            return (false, "Multiple SQL statements are not allowed");
        }

        // Additional safety checks
        if (normalizedQuery.Contains("--") || normalizedQuery.Contains("/*"))
        {
            // We already removed comments, so if they still exist, something is suspicious
            return (false, "Query contains suspicious comment patterns");
        }

        return (true, null);
    }

    private static string RemoveComments(string query)
    {
        // Remove single-line comments
        query = Regex.Replace(query, @"--[^\r\n]*", " ");

        // Remove multi-line comments
        query = Regex.Replace(query, @"/\*.*?\*/", " ", RegexOptions.Singleline);

        return query;
    }

    public static string EnforceRowLimit(string query, int maxRows = 100)
    {
        var normalizedQuery = query.Trim().TrimEnd(';');

        // Check if query already has a LIMIT clause
        var hasLimit = Regex.IsMatch(normalizedQuery, @"\bLIMIT\s+\d+", RegexOptions.IgnoreCase);
        var hasTop = Regex.IsMatch(normalizedQuery, @"\bTOP\s+\d+", RegexOptions.IgnoreCase);

        if (!hasLimit && !hasTop)
        {
            // Add LIMIT clause (works for PostgreSQL, MySQL, SQLite)
            // For SQL Server, we'd need different logic, but this is a safety fallback
            normalizedQuery += $" LIMIT {maxRows}";
        }

        return normalizedQuery;
    }
}
