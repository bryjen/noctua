# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## HARD RULES

**NEVER touch git.** Do not run any git commands (commit, push, add, reset, checkout, branch, merge, rebase, stash, etc.). You are permanently banned from interacting with git in any way.

**"Just talk to me" = no edits.** If the user says "just talk to me", "just explain", "just tell me", or any clear signal that they want a conversational answer, you MUST NOT make any file edits or tool calls beyond what is needed to answer verbally. Violating this is a hard failure.

## Blazor Patterns

**Parameter binding with expressions:**
Always prefix C# expressions (lambdas, method calls, ternaries) passed to Blazor component parameters with `@` and properly escape quotes:
```razor
@* CORRECT *@
<button @onclick="@(() => NavigationManager.NavigateTo(\"/page\"))">Go</button>
<div class="@(isActive ? \"active\" : \"inactive\")">Content</div>

@* WRONG *@
<button @onclick="() => NavigationManager.NavigateTo('/page')">Go</button>
<div class="@(isActive ? 'active' : 'inactive')">Content</div>
```

Never use single quotes for string literals in Blazor markup — always use double quotes with escaping when needed.

## Commands

```bash
# Build
dotnet build
dotnet build -c Release

# Run (development)
dotnet run --project src/SmartFinances.Web

# Test
dotnet test
dotnet test tests/SmartFinances.Web.Tests/SmartFinances.Web.Tests.csproj

# Docker
docker build -t smartfinances:latest -f src/SmartFinances.Web/Dockerfile .
```

Dev URLs: `http://localhost:5026` (HTTP) or `https://localhost:5000` (HTTPS)

## Architecture

**Stack:** .NET 10, ASP.NET Core Blazor with Interactive Server Components (SignalR-based), NUnit for testing.

**Key files:**
- `src/SmartFinances.Web/Program.cs` — DI registration and middleware pipeline
- `src/SmartFinances.Web/Components/App.razor` — root HTML shell
- `src/SmartFinances.Web/Components/Routes.razor` — client-side routing
- `src/SmartFinances.Web/Components/Layout/MainLayout.razor` — layout wrapper with error boundary
- `src/SmartFinances.Web/Components/Pages/` — routable page components

**ShadcnBlazor:** Included as a git submodule at `src/ShadcnBlazor/`. This is a Blazor port of shadcn/ui — components can be copied locally for full customization using its CLI tool.

**Rendering model:** All interactivity runs server-side over SignalR. The `ReconnectModal` component handles dropped connections automatically.

