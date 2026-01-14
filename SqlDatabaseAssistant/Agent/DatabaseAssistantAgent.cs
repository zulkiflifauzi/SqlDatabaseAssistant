using System.Text.Json;
using SqlDatabaseAssistant.Models;

namespace SqlDatabaseAssistant.Agent;

public class DatabaseAssistantAgent
{
    private readonly OpenAIClient _openAIClient;
    private readonly ToolRegistry _toolRegistry;
    private readonly List<AgentMessage> _conversationHistory;
    private const int MaxIterations = 10;

    public DatabaseAssistantAgent(string openAIApiKey, ToolRegistry toolRegistry)
    {
        _openAIClient = new OpenAIClient(openAIApiKey);
        _toolRegistry = toolRegistry;
        _conversationHistory = new List<AgentMessage>
        {
            new AgentMessage
            {
                Role = "system",
                Content = @"You are a helpful database assistant that can answer questions about databases by using the available tools.

Your tools:
- list_tables: Lists all tables in the database
- get_table_schema: Shows the structure of a table
- get_sample_data: Returns sample rows from a table
- get_table_relationships: Shows foreign key relationships
- execute_query: Executes SELECT queries to retrieve data
- ask_user_question: Ask the user for clarification when their question is ambiguous

When answering questions:
1. First understand what information you need
2. If the question is ambiguous or unclear, use ask_user_question to clarify BEFORE exploring the database
3. Use the appropriate tools to gather information (e.g., list tables, check schema)
4. Generate SQL queries when needed to answer analytical questions
5. Provide clear, helpful answers based on the results

Examples of when to ask for clarification:
- User asks about 'lab water data' but you don't know which table contains that
- User asks for 'recent orders' without specifying a time frame
- Multiple tables could contain the requested data
- User uses domain-specific terms you need explained

You can call multiple tools in sequence to build up your understanding before answering.
Always explain your reasoning and what you found."
            }
        };
    }

    public async Task<string> ProcessQuestionAsync(string question)
    {
        Console.WriteLine($"\n[Agent] Processing question: {question}");

        // Add user message to conversation
        _conversationHistory.Add(new AgentMessage
        {
            Role = "user",
            Content = question
        });

        var iteration = 0;
        while (iteration < MaxIterations)
        {
            iteration++;
            Console.WriteLine($"\n[Agent] Iteration {iteration}");

            // Get response from OpenAI with available tools
            var tools = _toolRegistry.GetAllToolDefinitions();
            var response = await _openAIClient.SendMessageAsync(_conversationHistory, tools);

            var choice = response.Choices.FirstOrDefault();
            if (choice == null)
            {
                return "Error: No response from AI";
            }

            var message = choice.Message;

            // Check if the AI wants to call tools
            if (message.ToolCalls != null && message.ToolCalls.Count > 0)
            {
                Console.WriteLine($"[Agent] AI requested {message.ToolCalls.Count} tool call(s)");

                // Add assistant's tool call message to history
                _conversationHistory.Add(new AgentMessage
                {
                    Role = "assistant",
                    Content = message.Content,
                    ToolCalls = message.ToolCalls.Select(tc => new ToolCall
                    {
                        Id = tc.Id,
                        Name = tc.Function.Name,
                        Arguments = tc.Function.Arguments
                    }).ToList()
                });

                // Execute each tool call
                foreach (var toolCall in message.ToolCalls)
                {
                    var toolName = toolCall.Function.Name;
                    var argumentsJson = toolCall.Function.Arguments;

                    Console.WriteLine($"[Agent] Executing tool: {toolName}");
                    Console.WriteLine($"[Agent] Arguments: {argumentsJson}");

                    // Parse arguments
                    Dictionary<string, object> parameters;
                    try
                    {
                        parameters = JsonSerializer.Deserialize<Dictionary<string, object>>(argumentsJson)
                            ?? new Dictionary<string, object>();
                    }
                    catch
                    {
                        parameters = new Dictionary<string, object>();
                    }

                    // Execute tool
                    var toolResult = await _toolRegistry.ExecuteTool(toolName, parameters);

                    var resultContent = toolResult.Success
                        ? toolResult.Data ?? "Tool executed successfully but returned no data"
                        : $"Error: {toolResult.Error}";

                    Console.WriteLine($"[Agent] Tool result: {(toolResult.Success ? "Success" : "Failed")}");

                    // Add tool result to conversation
                    _conversationHistory.Add(new AgentMessage
                    {
                        Role = "tool",
                        Content = resultContent,
                        ToolCallId = toolCall.Id,
                        ToolName = toolName
                    });
                }

                // Continue loop to let AI process tool results
                continue;
            }

            // No more tool calls - we have the final answer
            if (!string.IsNullOrWhiteSpace(message.Content))
            {
                Console.WriteLine("[Agent] Got final answer from AI");

                // Add assistant's final message to history
                _conversationHistory.Add(new AgentMessage
                {
                    Role = "assistant",
                    Content = message.Content
                });

                return message.Content;
            }

            // Safety: if we get here with no content and no tool calls, something is wrong
            if (choice.FinishReason == "stop")
            {
                return "The assistant completed without providing an answer.";
            }
        }

        return $"Maximum iterations ({MaxIterations}) reached. The query may be too complex.";
    }

    public void ClearHistory()
    {
        var systemMessage = _conversationHistory.First();
        _conversationHistory.Clear();
        _conversationHistory.Add(systemMessage);
    }

    public int GetConversationLength()
    {
        return _conversationHistory.Count - 1; // Exclude system message
    }
}
