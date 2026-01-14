# Agentic AI Examples - Interactive Clarification

This document demonstrates the **interactive clarification** feature where the agent can ask YOU questions when it needs more information.

## Example 1: Domain-Specific Terms

### Scenario: User uses lab-specific terminology

```
You: Can you show me the lab water data?

[Agent needs clarification]
Agent: I see several tables in the database. To help you find the lab water
       data, could you clarify what specific information you're looking for?

       For example:
       - Water quality test results
       - Water consumption/usage records
       - Water sample analysis data
       - Equipment water flow measurements

You: Water quality test results

Agent: Great! Let me check the database structure for water quality tests...

[Agent calls list_tables]
[Agent calls get_table_schema on relevant tables]
[Agent calls execute_query]

Agent: I found the water quality test results. Here are the most recent entries
       from the water_quality_tests table...
       [Shows results]
```

## Example 2: Ambiguous Time Ranges

### Scenario: User asks about "recent" data without specifying timeframe

```
You: Show me recent customer orders

[Agent needs clarification]
Agent: I can retrieve recent customer orders for you. What time period would
       you like to see?

       - Last 7 days
       - Last 30 days
       - Last 3 months
       - This year
       - Custom date range

You: Last 30 days

Agent: Perfect! Let me retrieve customer orders from the last 30 days...

[Agent executes query with date filter]

Agent: Here are the customer orders from the last 30 days:
       [Shows results with order details]
```

## Example 3: Multiple Possible Tables

### Scenario: Data could be in several tables

```
You: What's the status of our inventory?

[Agent needs clarification]
Agent: I found multiple tables related to inventory. Which aspect would you
       like to check?

       - Current stock levels (products table)
       - Inventory movements/transactions (inventory_log table)
       - Warehouse locations (warehouse_inventory table)
       - Low stock alerts (inventory_alerts table)

You: Current stock levels

Agent: Got it! Let me show you the current stock levels...

[Agent retrieves data from products table]

Agent: Here are the current stock levels:
       [Shows product inventory with quantities]
```

## Example 4: Missing Context for Analysis

### Scenario: Analytical question needs more parameters

```
You: Show me the top customers

[Agent needs clarification]
Agent: I'd be happy to show you the top customers. To give you the most useful
       results, could you clarify:

       1. How many customers? (top 5, 10, 20?)
       2. Ranked by what metric?
          - Total order value
          - Number of orders
          - Recent activity
          - Average order size

You: Top 10 by total order value

Agent: Excellent! Let me calculate the top 10 customers by total order value...

[Agent joins customers and orders tables]
[Agent executes aggregation query]

Agent: Here are your top 10 customers by total order value:
       [Shows ranked list with customer names and order totals]
```

## Example 5: Unknown Table Structure

### Scenario: Agent needs to understand your database schema

```
You: Get me the employee performance metrics

[Agent needs clarification]
Agent: I found an employees table, but I don't see a specific "performance
       metrics" table. Could you help me understand:

       - Is performance data stored in a separate table?
       - What metrics define performance in your system?
         (e.g., sales numbers, project completions, ratings)
       - Should I calculate metrics from related tables like sales, tasks, etc.?

You: Calculate it from their sales numbers in the sales table

Agent: Perfect! I'll calculate employee performance based on their sales data...

[Agent joins employees and sales tables]
[Agent performs calculations]

Agent: Here are the employee performance metrics based on sales:
       [Shows employee rankings with sales totals]
```

## Why This Matters for Agentic AI

The **ask_user_question** tool demonstrates several advanced agentic AI concepts:

### 1. **Adaptive Reasoning**
The agent recognizes when it lacks information and proactively seeks it, rather than making assumptions or failing.

### 2. **Autonomous Decision Making**
The agent **decides on its own** when to ask for clarification. This isn't hardcoded - GPT-4 analyzes the question and determines if clarification is needed.

### 3. **Context Building**
By asking questions, the agent builds a better understanding of:
- Your database structure
- Your domain terminology
- Your specific needs

### 4. **Natural Interaction**
The conversation feels more like talking to a human assistant who asks follow-up questions, rather than a rigid query interface.

### 5. **Error Prevention**
By clarifying ambiguity upfront, the agent avoids:
- Querying the wrong tables
- Making incorrect assumptions
- Providing irrelevant results
- Wasting API calls on wrong approaches

## How It Works Internally

When you ask: **"Show me the lab water data"**

1. **GPT-4 receives** your question + available tools
2. **GPT-4 analyzes** the question and recognizes "lab water data" is ambiguous
3. **GPT-4 decides** to call `ask_user_question` tool (autonomous choice!)
4. **Agent executes** the tool, which prompts you for clarification
5. **You respond** with specific information
6. **GPT-4 receives** your clarification as a tool result
7. **GPT-4 continues** with the correct approach based on your answer

**Key Insight**: Steps 2-3 are entirely autonomous. You didn't tell the agent to ask - it figured that out on its own!

## Try It Yourself

Run the application and try these ambiguous questions:

```
"Show me the lab water data"
"Get me recent orders"
"What's the inventory status?"
"Show me top customers"
"Find high-value transactions"
"Check equipment maintenance records"
```

Watch how the agent decides whether to ask for clarification or proceed directly!

---

**This interactive clarification capability is what makes the assistant truly "agentic" - it can adapt its behavior based on context and actively participate in a dialogue to achieve your goals.**
