using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SqlDatabaseAssistant.Agent;
using SqlDatabaseAssistant.Database;

namespace SqlDatabaseAssistant;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("========================================");
        Console.WriteLine("  SQL Database Assistant Agent");
        Console.WriteLine("  Powered by OpenAI GPT-4");
        Console.WriteLine("========================================\n");

        // Load configuration
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        var openAIApiKey = configuration["OpenAI:ApiKey"];
        var dbProviderStr = configuration["Database:Provider"];
        var connectionString = configuration["Database:ConnectionString"];

        // Validate configuration
        if (string.IsNullOrWhiteSpace(openAIApiKey) || openAIApiKey == "your-openai-api-key-here")
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("ERROR: OpenAI API key not configured!");
            Console.ResetColor();
            Console.WriteLine("\nPlease update appsettings.json with your OpenAI API key.");
            Console.WriteLine("You can get one at: https://platform.openai.com/api-keys\n");
            return;
        }

        if (string.IsNullOrWhiteSpace(dbProviderStr) || string.IsNullOrWhiteSpace(connectionString))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("ERROR: Database configuration not set!");
            Console.ResetColor();
            Console.WriteLine("\nPlease update appsettings.json with your database connection details.\n");
            return;
        }

        // Parse database provider
        if (!Enum.TryParse<DatabaseProvider>(dbProviderStr, true, out var dbProvider))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"ERROR: Invalid database provider: {dbProviderStr}");
            Console.ResetColor();
            Console.WriteLine("\nSupported providers: SqlServer, PostgreSQL, MySQL, SQLite\n");
            return;
        }

        Console.WriteLine($"Database Provider: {dbProvider}");
        Console.WriteLine($"Connection String: {MaskConnectionString(connectionString)}\n");

        // Initialize components
        DatabaseConnectionFactory connectionFactory;
        try
        {
            connectionFactory = new DatabaseConnectionFactory(dbProvider, connectionString);

            // Test connection
            Console.Write("Testing database connection... ");
            using (var conn = connectionFactory.CreateConnection())
            {
                await conn.OpenAsync();
            }
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✓ Connected");
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"✗ Failed");
            Console.ResetColor();
            Console.WriteLine($"\nError: {ex.Message}\n");
            return;
        }

        var toolRegistry = new ToolRegistry(connectionFactory);
        var agent = new DatabaseAssistantAgent(openAIApiKey, toolRegistry);

        Console.WriteLine("\nAvailable tools:");
        foreach (var toolName in toolRegistry.GetToolNames())
        {
            Console.WriteLine($"  • {toolName}");
        }

        Console.WriteLine("\n========================================");
        Console.WriteLine("Agent initialized and ready!");
        Console.WriteLine("========================================\n");

        PrintHelp();

        // Interactive loop
        while (true)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write("\nYou: ");
            Console.ResetColor();

            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                continue;
            }

            // Handle commands
            switch (input.Trim().ToLower())
            {
                case "exit":
                case "quit":
                case "q":
                    Console.WriteLine("\nGoodbye!");
                    return;

                case "clear":
                case "reset":
                    agent.ClearHistory();
                    Console.WriteLine("✓ Conversation history cleared.");
                    continue;

                case "help":
                case "?":
                    PrintHelp();
                    continue;

                case "examples":
                    PrintExamples();
                    continue;
            }

            // Process question with agent
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\nAssistant: ");
            Console.ResetColor();

            try
            {
                var answer = await agent.ProcessQuestionAsync(input);

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine(answer);
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Error: {ex.Message}");
                Console.ResetColor();

                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Details: {ex.InnerException.Message}");
                }
            }
        }
    }

    static void PrintHelp()
    {
        Console.WriteLine("\n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Console.WriteLine("Commands:");
        Console.WriteLine("  examples  - Show example questions");
        Console.WriteLine("  clear     - Clear conversation history");
        Console.WriteLine("  help      - Show this help message");
        Console.WriteLine("  exit      - Exit the application");
        Console.WriteLine("\nAsk me anything about your database!");
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
    }

    static void PrintExamples()
    {
        Console.WriteLine("\n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Console.WriteLine("Example Questions:");
        Console.WriteLine("\n  Discovery:");
        Console.WriteLine("    • What tables are in the database?");
        Console.WriteLine("    • Show me the structure of the users table");
        Console.WriteLine("    • What are the relationships between tables?");
        Console.WriteLine("\n  Data Exploration:");
        Console.WriteLine("    • Show me sample data from the orders table");
        Console.WriteLine("    • How many rows are in the products table?");
        Console.WriteLine("    • What columns does the customers table have?");
        Console.WriteLine("\n  Analytical:");
        Console.WriteLine("    • Who are our top 10 customers by order value?");
        Console.WriteLine("    • What products haven't been ordered in the last month?");
        Console.WriteLine("    • Show me the average order value by customer");
        Console.WriteLine("    • Which products are low in stock?");
        Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n");
    }

    static string MaskConnectionString(string connectionString)
    {
        // Mask sensitive parts of connection string
        var parts = connectionString.Split(';');
        var masked = new List<string>();

        foreach (var part in parts)
        {
            if (part.Contains("password", StringComparison.OrdinalIgnoreCase) ||
                part.Contains("pwd", StringComparison.OrdinalIgnoreCase))
            {
                masked.Add(part.Split('=')[0] + "=***");
            }
            else
            {
                masked.Add(part);
            }
        }

        return string.Join(';', masked);
    }
}
