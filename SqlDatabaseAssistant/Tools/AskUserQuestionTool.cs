using SqlDatabaseAssistant.Models;

namespace SqlDatabaseAssistant.Tools;

public class AskUserQuestionTool : IDatabaseTool
{
    public string Name => "ask_user_question";

    public string Description => "Ask the user a clarifying question when you need more information to answer their query. Use this when the question is ambiguous, when you need to know which specific data they want, or when there are multiple ways to interpret their request.";

    public async Task<ToolResult> ExecuteAsync(Dictionary<string, object> parameters)
    {
        if (!parameters.ContainsKey("question"))
        {
            return ToolResult.CreateError("Missing required parameter: question");
        }

        var question = parameters["question"].ToString() ?? "";
        if (string.IsNullOrWhiteSpace(question))
        {
            return ToolResult.CreateError("Question cannot be empty");
        }

        // Display the question to the user
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"\n[Agent needs clarification]");
        Console.ResetColor();
        Console.WriteLine($"Agent: {question}");

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write("\nYou: ");
        Console.ResetColor();

        // Get user's response
        var userResponse = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(userResponse))
        {
            return ToolResult.CreateError("User did not provide a response");
        }

        // Return the user's answer to the agent
        return await Task.FromResult(ToolResult.CreateSuccess(
            $"User responded: {userResponse}",
            new Dictionary<string, object>
            {
                ["user_answer"] = userResponse
            }
        ));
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
                        ["question"] = new PropertyDefinition
                        {
                            Type = "string",
                            Description = "The clarifying question to ask the user. Be specific and helpful."
                        }
                    },
                    Required = new List<string> { "question" }
                }
            }
        };
    }
}
