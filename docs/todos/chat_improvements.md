● Here's what you've got: a personal finance AI (Finis) that can search transactions, manage budgets, and browse the web. The enrichment model is solid — transactions have category,
merchant, logo, recurring flags, tags, notes, and goal linkage already modeled.

Here are ideas that fit naturally into what's already there:

  ---
Spending insights & patterns
- "Why did my grocery spend spike this month?" — a tool that diffs spending by category across months. You have the transaction data, it just needs a plugin.
- Recurring transaction detection — the IsRecurring flag exists on TransactionEnrichment but something has to populate it. Finis could identify and surface subscriptions you forgot
  about.

Goals
- LinkedGoalId is already on TransactionEnrichment but there's no Goal model yet. A savings goal system where Finis tracks progress and warns you when spending threatens a goal feels
  like a natural next feature.

Proactive nudges
- Finis notices mid-month you're on track to blow your dining budget and surfaces it unprompted. Could be a scheduled job that writes a message into a chat session, or just a banner
  that links to chat.

Transaction annotation via chat
- "Mark all my Uber charges this month as commute" — a tool that bulk-updates enrichment tags/categories through conversation. The enrichment model supports user overrides already.

Financial Q&A with context
- Finis can already web search, but combining that with your personal data is powerful. "Is my grocery spend normal for a household of 2 in Seattle?" — searches for benchmarks, then
  compares to your actual data.

Net worth / account snapshot
- If you ever pull account balances from Plaid, Finis could answer "what's my financial picture right now?" in one message.

  ---
Which of these resonates most, or is there a direction you're already leaning?