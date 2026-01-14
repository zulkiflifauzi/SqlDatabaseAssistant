# Quick Setup Guide

## 1. Install Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- OpenAI API key from [OpenAI Platform](https://platform.openai.com/api-keys)
- A database to connect to (SQLite, SQL Server, PostgreSQL, or MySQL)

## 2. Configure Your API Key

**Option A: Using appsettings.json (easier)**

Edit `appsettings.json` and replace the placeholder:

```json
{
  "OpenAI": {
    "ApiKey": "sk-your-actual-key-here"
  }
}
```

**Option B: Using environment variables (more secure)**

Set an environment variable:

```bash
# Windows (PowerShell)
$env:OPENAI_API_KEY="sk-your-actual-key-here"

# Windows (CMD)
set OPENAI_API_KEY=sk-your-actual-key-here

# Linux/Mac
export OPENAI_API_KEY="sk-your-actual-key-here"
```

## 3. Configure Your Database

Edit `appsettings.json` with your database details:

### SQLite (Easiest - No Server Required)

```json
{
  "Database": {
    "Provider": "SQLite",
    "ConnectionString": "Data Source=C:\\path\\to\\your\\database.db"
  }
}
```

### SQL Server

```json
{
  "Database": {
    "Provider": "SqlServer",
    "ConnectionString": "Server=localhost;Database=YourDB;Integrated Security=true;"
  }
}
```

Or with username/password:
```
Server=localhost;Database=YourDB;User Id=sa;Password=YourPassword;TrustServerCertificate=true
```

### PostgreSQL

```json
{
  "Database": {
    "Provider": "PostgreSQL",
    "ConnectionString": "Host=localhost;Port=5432;Database=yourdb;Username=postgres;Password=yourpassword"
  }
}
```

### MySQL

```json
{
  "Database": {
    "Provider": "MySQL",
    "ConnectionString": "Server=localhost;Port=3306;Database=yourdb;Uid=root;Pwd=yourpassword;"
  }
}
```

## 4. Run the Application

```bash
cd SqlDatabaseAssistant
dotnet run
```

## 5. Test It Out

Try these commands:

```
You: What tables are in the database?
You: Show me the structure of [your-table-name]
You: examples
```

**Try the Interactive Clarification feature:**

The agent can ask YOU questions when it needs more information! Try asking something ambiguous:

```
You: Show me the recent sales data

[Agent may ask you:]
Agent: What time period would you like to see? (last 7 days, 30 days, this month?)

You: Last 30 days

Agent: [Proceeds to retrieve the data]
```

This makes the agent more helpful and interactive!

## Git Setup (Optional)

If you're using version control:

```bash
# Initialize git repository
git init

# The .gitignore is already configured to protect your API keys
# It ignores appsettings.json so your keys stay private

# Make your first commit
git add .
git commit -m "Initial commit: Agentic AI SQL Database Assistant"
```

⚠️ **IMPORTANT**: Never commit files with real API keys!

## Troubleshooting

### "OpenAI API key not configured"
- Check that your API key starts with `sk-`
- Ensure there are no extra spaces
- Verify the key is valid at https://platform.openai.com/api-keys

### "Database connection failed"
- Verify your connection string
- Check that the database server is running
- Test the connection with a database client first
- For SQLite, ensure the database file exists

### "Package restore failed"
```bash
dotnet restore
dotnet build
```

### "Permission denied" on database file
- Check file permissions
- On Windows, run as Administrator if needed
- On Linux/Mac: `chmod 644 database.db`

## What's Next?

1. Read the [README.md](README.md) to understand how agentic AI works
2. Try asking complex questions to see the agent's decision-making
3. Watch the console output to see which tools the agent chooses
4. Explore the code to learn agentic patterns

## Need Help?

- OpenAI Documentation: https://platform.openai.com/docs
- .NET Documentation: https://docs.microsoft.com/dotnet
- SQLite Browser: https://sqlitebrowser.org (for viewing SQLite databases)

Happy learning! 🤖
