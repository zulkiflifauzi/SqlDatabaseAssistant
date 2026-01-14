# SQL Database Assistant Agent

An **agentic AI application** that intelligently answers questions about databases using OpenAI's GPT-4 and autonomous tool selection.

## What is Agentic AI?

This application demonstrates **agentic AI** - AI systems that can:
- 🤖 **Autonomously decide** which tools to use based on the task
- 🔄 **Iterate and plan** multi-step processes to solve problems
- 🔧 **Use tools** (functions) to interact with the environment
- 🧠 **Reason through problems** rather than just pattern-matching
- 🎯 **Synthesize information** from multiple sources into coherent answers

Unlike traditional AI that simply returns text, agentic AI **acts** - making decisions, calling tools, and orchestrating complex workflows autonomously.

## How This Agent Works

When you ask a question like **"Who are my top 10 customers?"**, the agent:

1. **Understands** the question needs customer data and ordering/aggregation
2. **Plans** its approach by deciding which tools to use
3. **Executes** tool calls in the right order:
   - Calls `list_tables` to discover available tables
   - Calls `get_table_schema` to understand table structures
   - Calls `get_table_relationships` to see how tables connect
   - Generates and executes SQL via `execute_query`
4. **Synthesizes** the results into a natural language answer

**Key Point**: The agent autonomously decides this sequence - it's not hardcoded!

## Architecture

```
DatabaseAssistantAgent (Orchestrator)
    ↓
OpenAI GPT-4 (Decision Engine)
    ↓
ToolRegistry (6 Database Tools)
    ├── list_tables
    ├── get_table_schema
    ├── get_sample_data
    ├── get_table_relationships
    ├── execute_query (with safety validation)
    └── ask_user_question (interactive clarification)
```

## Available Tools

The agent has access to 6 specialized database tools:

| Tool | Purpose | Example Use |
|------|---------|-------------|
| **list_tables** | List all tables/views | Discovering what data exists |
| **get_table_schema** | Show table structure | Understanding columns and types |
| **get_sample_data** | Get sample rows | Seeing actual data format |
| **get_table_relationships** | Show foreign keys | Understanding table connections |
| **execute_query** | Run SELECT queries | Retrieving specific data |
| **ask_user_question** | Ask clarifying questions | When user's request is ambiguous |

## Interactive Clarification

One of the key agentic features is the ability to **ask clarifying questions** when the agent needs more information:

### Example Interaction:

```
You: Can you show me the lab water data?

[Agent needs clarification]
Agent: I found several tables that might contain lab water data. Could you please
       clarify which specific data you're looking for? For example:
       - Water quality measurements
       - Water usage records
       - Lab equipment water consumption
       - Water test results

You: Water quality measurements

Agent: Great! Let me retrieve the water quality measurements for you...
```

### When the Agent Asks Questions:

The agent will autonomously decide to ask for clarification when:
- ✓ Your question uses domain-specific terms that aren't clear from the database
- ✓ Multiple tables could contain the requested data
- ✓ Time ranges or filters need to be specified (e.g., "recent" orders)
- ✓ The relationship between tables is ambiguous
- ✓ You ask about data that doesn't obviously map to table names

This makes the interaction more natural and helps the agent provide exactly what you need!

## Safety Features

- ✅ **Read-only queries**: Only SELECT statements allowed
- ✅ **SQL injection prevention**: Query validation and sanitization
- ✅ **Row limits**: Maximum 100-1000 rows per query
- ✅ **Timeout protection**: 30-second query timeout
- ✅ **Dangerous keyword blocking**: Prevents DROP, DELETE, UPDATE, etc.

## Setup Instructions

### Important: API Key Security

⚠️ **NEVER commit your actual API keys to version control!**

The project includes:
- `appsettings.template.json` - Safe template (committed to git)
- `appsettings.json` - Your actual config (gitignored)

**First time setup:**
```bash
# Copy the template to create your config file
cp appsettings.template.json appsettings.json
```

Then edit `appsettings.json` with your real API key.

### 1. Configure OpenAI API Key

Edit `appsettings.json`:

```json
{
  "OpenAI": {
    "ApiKey": "sk-YOUR-ACTUAL-API-KEY-HERE",
    "Model": "gpt-4-turbo-preview"
  }
}
```

Get your API key at: https://platform.openai.com/api-keys

### 2. Configure Database Connection

Update `appsettings.json` with your database details:

#### SQLite (Simplest)
```json
{
  "Database": {
    "Provider": "SQLite",
    "ConnectionString": "Data Source=C:\\path\\to\\your\\database.db"
  }
}
```

#### SQL Server
```json
{
  "Database": {
    "Provider": "SqlServer",
    "ConnectionString": "Server=localhost;Database=YourDB;Integrated Security=true;"
  }
}
```

#### PostgreSQL
```json
{
  "Database": {
    "Provider": "PostgreSQL",
    "ConnectionString": "Host=localhost;Database=yourdb;Username=user;Password=pass"
  }
}
```

#### MySQL
```json
{
  "Database": {
    "Provider": "MySQL",
    "ConnectionString": "Server=localhost;Database=yourdb;User=user;Password=pass"
  }
}
```

### 3. Run the Application

```bash
cd SqlDatabaseAssistant
dotnet run
```

## Usage Examples

### Discovery Questions
```
You: What tables are in the database?
You: Show me the structure of the users table
You: What are the relationships between tables?
```

### Data Exploration
```
You: Show me sample data from the orders table
You: How many rows are in the products table?
You: What columns does the customers table have?
```

### Analytical Questions
```
You: Who are our top 10 customers by order value?
You: What products haven't been ordered in the last month?
You: Show me the average order value by customer
You: Which products are low in stock?
```

## Commands

| Command | Description |
|---------|-------------|
| `examples` | Show example questions |
| `clear` | Clear conversation history |
| `help` | Show help message |
| `exit` | Exit the application |

## Learning Agentic AI Concepts

### 1. Tool Use / Function Calling

The agent can call functions with parameters:

```
Agent decides → Call get_table_schema(table_name: "users")
Tool executes → Returns schema information
Agent receives result → Uses it to formulate next step
```

### 2. Multi-Step Planning

For complex questions, the agent chains multiple tool calls:

```
Question: "Who are my best customers?"
Step 1: list_tables → Find customer and order tables
Step 2: get_table_schema → Understand structure
Step 3: get_table_relationships → See how they connect
Step 4: execute_query → Run aggregation query with JOIN
```

### 3. Adaptive Reasoning

The agent adjusts its strategy based on results:
- If a table doesn't exist, it finds alternatives
- If a query fails, it reformulates the approach
- If data is unclear, it requests sample data

### 4. Autonomous Decision Making

**You don't tell the agent which tools to use** - it figures it out! This is the essence of agentic AI.

## Project Structure

```
SqlDatabaseAssistant/
├── Program.cs                     # CLI interface
├── Agent/
│   ├── DatabaseAssistantAgent.cs  # Main orchestrator (agentic loop)
│   ├── OpenAIClient.cs            # OpenAI API integration
│   ├── ToolRegistry.cs            # Tool management
│   └── QueryValidator.cs          # SQL safety checks
├── Tools/
│   ├── IDatabaseTool.cs           # Tool interface
│   ├── ListTablesTool.cs          # List tables
│   ├── GetTableSchemaTool.cs      # Get schema
│   ├── GetSampleDataTool.cs       # Sample data
│   ├── GetTableRelationshipsTool.cs # Foreign keys
│   └── ExecuteQueryTool.cs        # Execute queries
├── Database/
│   ├── DatabaseConnectionFactory.cs # Multi-DB support
│   └── DatabaseProvider.cs        # DB type enum
└── Models/
    ├── ToolResult.cs              # Tool execution results
    ├── AgentMessage.cs            # Conversation messages
    ├── TableSchema.cs             # Schema models
    └── ToolDefinition.cs          # OpenAI function schemas
```

## Extending the Agent

### Add New Tools

1. Create a new class implementing `IDatabaseTool`
2. Define the tool's name, description, and parameters
3. Implement the `ExecuteAsync` method
4. Add to `ToolRegistry`

The agent will automatically discover and use the new tool!

### Example: Add a "Table Statistics" Tool

```csharp
public class GetTableStatsTool : IDatabaseTool
{
    public string Name => "get_table_stats";
    public string Description => "Returns statistics about a table (row count, size, etc.)";

    // Implementation...
}
```

## Troubleshooting

### "OpenAI API key not configured"
- Check that `appsettings.json` has your actual API key
- Ensure the key starts with `sk-`

### "Database connection failed"
- Verify your connection string is correct
- Check that the database server is running
- Ensure you have network access to the database

### "Query validation failed"
- The agent tried to run a non-SELECT query
- Only SELECT statements are allowed for safety
- Check the error message for details

## Cost Considerations

This application calls OpenAI's API, which costs money:
- **GPT-4 Turbo**: ~$0.01-0.03 per question (depending on complexity)
- Simple questions: 1-2 tool calls
- Complex questions: 3-5 tool calls

Monitor your usage at: https://platform.openai.com/usage

## What You've Learned

By exploring this project, you've learned:

✅ **Agentic AI architecture** - How to build autonomous AI systems
✅ **Tool use patterns** - Function calling with LLMs
✅ **Agent orchestration** - Managing conversation loops and tool execution
✅ **Safety patterns** - Validating and sandboxing AI-generated actions
✅ **Multi-step reasoning** - How agents plan and execute complex tasks

## Next Steps

1. **Try it with your database** - See the agent explore your real data
2. **Ask complex questions** - Watch the agent's decision-making process
3. **Add new tools** - Extend the agent's capabilities
4. **Study the code** - Understand how agentic patterns work

## Resources

- [OpenAI Function Calling Guide](https://platform.openai.com/docs/guides/function-calling)
- [Anthropic Claude API](https://docs.anthropic.com) - Alternative AI provider
- [LangChain](https://python.langchain.com) - Framework for building LLM applications

---

**Built with C# and OpenAI GPT-4** | An educational agentic AI project
