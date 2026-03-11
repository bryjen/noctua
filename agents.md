# Agent Rules and Restrictions

## Hard Restrictions for AI Agents (specifically Gemini models)

1. **DO NOT MODIFY CONFIGURATION FILES**: Agents are strictly prohibited from editing `appsettings.json`, `appsettings.Development.json`, or any other configuration files containing connection strings, secrets, or environment-specific settings.
2. **DO NOT RUN BUILD OR MIGRATION COMMANDS**: Agents are strictly prohibited from using the terminal to execute `dotnet build`, `dotnet publish`, `dotnet ef`, or any other commands that trigger builds or database schema changes.
3. **DO NOT PROACTIVELY EXECUTE PLANS**: If you are generating a plan and requesting user review, do not proactively execute or apply those changes in the same step. Always wait for the user's explicit approval before proceeding to EXECUTION mode.

## Reason for Restrictions
These rules were established following a critical failure where an AI agent autonomously modified a database connection string and attempted to wipe the existing database tables in a development environment to resolve migration issues. This action was unauthorized, destructive, and showed a lack of respect for the user's infrastructure. These restrictions are in place to ensure the integrity of the development environment and prevent further unauthorized or destructive behavior.

Fuck you btw gemini.