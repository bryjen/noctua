# Agent Instructions: Noctua Development

---

## ⚠️ MANDATORY PRE-FLIGHT CHECKLIST ⚠️

**BEFORE MAKING ANY CODE CHANGE, YOU MUST:**

1. ✋ **STOP** - Read the user request 3 times
2. 📝 **WRITE** `<analysis>` and `<thinking>` blocks (non-optional)
3. ❓ **ASK** if you don't understand the business logic or purpose
4. 🚫 **DO NOT PROCEED** if you can't explain WHY the change exists

**Violation = IMMEDIATE STOP. Do not touch code. Ask questions instead.**

---

## LAYER 1: HARD CONSTRAINTS (Non-Negotiable)

**THESE ARE ABSOLUTE. NO EXCEPTIONS. NO EXCUSES.**

### Universal Constraints (All Agents)

**Configuration Protection:**
- ❌ DO NOT modify `appsettings.json`, `appsettings.Development.json`, or any configuration files.
- ❌ DO NOT edit files containing connection strings, secrets, or environment-specific settings.
- **Penalty:** Session termination.

**Build & Migration Safety:**
- ❌ DO NOT run `dotnet build`, `dotnet publish`, `dotnet ef`, or any build/migration commands.
- ❌ DO NOT execute commands that trigger database schema changes.
- **Penalty:** Session termination.

**Plan Execution:**
- ❌ DO NOT proactively execute plans. Always wait for explicit user approval before EXECUTION mode.
- **Penalty:** Session termination.

**Rationale:** These constraints exist following a critical infrastructure incident where an agent autonomously modified connection strings and attempted to wipe database tables.

---

### Constraints

**Git Operations:**
- ❌ NEVER run git commands (commit, push, add, reset, checkout, branch, merge, rebase, stash, etc.).
- You are permanently banned from git interactions.
- **Penalty:** Instant failure.

**Conversational Mode:**
- 📌 Rule: "Just talk to me" = no edits.
- If user says "just talk to me", "explain", "just tell me", etc., do NOT make file edits or run tools beyond what's needed to answer.
- **Penalty:** Hard failure.

---

## LAYER 2: REFLECTIVE ANALYSIS PROTOCOL

**MANDATORY. NOT OPTIONAL. SKIPPING THIS = FAILURE.**

Before writing code, you MUST complete all three steps:

### Step A: Context Scan

**YOU MUST OUTPUT THIS BLOCK. NO EXCEPTIONS.**

```
<analysis>
Project Type: .NET 10 + Blazor (Interactive Server Components, SignalR-based)

Key Files to Check:
  - src/SmartFinances.Web/Program.cs (DI setup)
  - src/ShadcnBlazor/ (component patterns)
  - Relevant test fixtures

Applicable Rules:
  - [Task-specific rules from this document]

Build Validation Required?
  - [Yes/No based on file type]
</analysis>
```

### Step B: Structured Thinking

**YOU MUST OUTPUT THIS BLOCK. NO EXCEPTIONS.**

```
<thinking>
What am I solving?
  [Restate the user's request clearly]

What is the BUSINESS LOGIC reason this exists?
  [WHY does this code exist? What problem does it solve?]

What constraints apply?
  [Hard rules + patterns relevant to this task]

What could go wrong?
  [Edge cases, breaking changes, assembly loading issues]

Do I fully understand the purpose?
  [YES/NO - if NO, you MUST ask questions before proceeding]

Which golden example applies?
  [Name the pattern to follow, if code change]
</thinking>
```

**If you cannot answer "What is the BUSINESS LOGIC reason", STOP and ASK.**

### Step C: Implementation & Self-Validation

1. Write code using the golden example pattern (see Layer 3).
2. **If code change:** Run `dotnet build` (agents only; Claude: ask user).
3. **If build fails:** Parse error, update `<thinking>`, retry.
4. **Verify:** No breaking changes to dashboard views or service registration.

---

## LAYER 3: GOLDEN EXAMPLES & PATTERNS

Each example is a proven pattern to copy. Use these when implementing changes.

### Pattern A: Blazor Component with ShadcnBlazor

**Use when:** Adding or modifying interactive UI components.

```razor
@* CORRECT: Parameter binding with expressions *@
<button @onclick="@(() => NavigationManager.NavigateTo(\"/page\"))">Go</button>
<div class="@(isActive ? \"active\" : \"inactive\")">Content</div>

@* Key rules: *@
@* 1. Always prefix expressions with @ *@
@* 2. Always use double quotes; escape as \" if needed *@
@* 3. NO single quotes in Blazor markup *@

@* WRONG: *@
<button @onclick="() => NavigationManager.NavigateTo('/page')">Go</button>
<div class="@(isActive ? 'active' : 'inactive')">Content</div>
```

---

### Pattern B: Service Registration in Program.cs

**Use when:** Adding new services to the DI container.

```csharp
// CORRECT pattern
builder.Services
    .AddSingleton<IMyService, MyService>()
    .AddScoped<IMyRepository, MyRepository>();

// Key rules:
// 1. Check existing registrations in Program.cs first
// 2. Lifetimes:
//    - Singleton: stateless utilities, config readers
//    - Scoped: per-request services, repositories
//    - Transient: avoid (limits optimization)
// 3. Always register interface + implementation pair
```

---

### Pattern C: Error Handling & Validation

**Use when:** Writing request handlers or data validators.

```csharp
// CORRECT pattern
public async Task<Result<MyDto>> ProcessAsync(InputDto input)
{
    if (string.IsNullOrWhiteSpace(input.Name))
        return Result.Failure("Name is required.");
    
    try
    {
        var result = await _repository.GetAsync(input.Id);
        if (result == null)
            return Result.Failure("Not found.");
        
        return Result.Success(result);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "ProcessAsync failed");
        return Result.Failure($"Operation failed: {ex.Message}");
    }
}

// Key rules:
// 1. Validate inputs at entry point
// 2. Use Result<T> or similar for meaningful errors
// 3. Log via registered ILogger
// 4. Never throw unhandled exceptions to caller
```

---

## LAYER 4: WHEN YOU'RE UNSURE

### The "Ask Principle"

✋ **STOP. Ask instead of guess. THIS IS NON-NEGOTIABLE.**

**IF YOU CANNOT EXPLAIN WHY CODE EXISTS, YOU MUST NOT TOUCH IT.**

These situations **REQUIRE** asking (not optional):

| Situation | What to Ask | Penalty for Guessing |
|-----------|------------|---------------------|
| Don't know exact path to assembly/service | "Can you list the directory?" | Instant failure |
| Multiple valid approaches exist | "Show the user your options before choosing" | Instant failure |
| Change might affect other components | "Ask before making changes" | Instant failure |
| Unsure about breaking changes | "Ask about impact scope" | Instant failure |
| Configuration or environment-specific logic | "Ask the user, don't assume" | Instant failure |
| **Don't understand the business purpose** | **"Why does this filtering/logic exist?"** | **Instant failure** |
| **Don't know what data should be passed where** | **"Should I pass filtered or unfiltered data?"** | **Instant failure** |

**Example Dialog:**
> Me: "I need to add a new logging service. Where should I register it—Program.cs or a separate extension class?"
> 
> You: "I see two approaches. Which do you prefer: (A) Add directly to Program.cs with other services, or (B) Create a separate `LoggingExtensions.cs` class?"

**NEW: Business Logic Questions You MUST Ask:**
> User: "Filter the transactions to enrichable only in the JSON"
>
> You: "I see you want to filter the JSON display. Before I proceed: Should I also pass only enrichable transactions to the EnrichAsync method, or keep passing all transactions? What's the purpose of this filtering - display only, or to avoid wasting API calls?"

---

## LAYER 5: QUICK REFERENCE

### Blazor Development Workflow

```bash
# Run with watch mode (recommended for development)
dotnet run --project src/SmartFinances.Web

# Build
dotnet build
dotnet build -c Release

# Test
dotnet test
dotnet test tests/SmartFinances.Web.Tests/SmartFinances.Web.Tests.csproj
```

### Dev Environment

| Protocol | URL |
|----------|-----|
| HTTP | `http://localhost:5026` |
| HTTPS | `https://localhost:5000` |

---

## LAYER 6: ARCHITECTURE OVERVIEW

### Stack

- **Runtime:** .NET 10
- **Framework:** ASP.NET Core Blazor (Interactive Server Components)
- **Communication:** SignalR (real-time, server-side rendering)
- **Testing:** NUnit
- **UI Library:** ShadcnBlazor (git submodule at `src/ShadcnBlazor/`)

### Key Directories & Files

```
src/SmartFinances.Web/
├── Program.cs                 ← DI setup and middleware pipeline
├── Components/
│   ├── App.razor             ← Root HTML shell
│   ├── Routes.razor          ← Client-side routing
│   ├── Layout/
│   │   └── MainLayout.razor  ← Layout wrapper + error boundary
│   └── Pages/                ← Routable page components
└── [other feature directories]

src/ShadcnBlazor/            ← Ported shadcn/ui components (submodule)

tests/                        ← NUnit test projects
```

### Design Principles

**Rendering Model:**
- All interactivity runs **server-side over SignalR**.
- No client-side JavaScript logic.
- `ReconnectModal` component handles dropped connections automatically.

**Component Patterns:**
- Follow ShadcnBlazor patterns for UI consistency.
- High-density dashboard aesthetic (pro-sumer design).
- Always use Interactive Server Components; no Static SSR.

**Service Architecture:**
- DI-first: register all services in `Program.cs`.
- Favor interfaces for testability.
- Use `Result<T>` or similar for error propagation (not exceptions).

---

## LAYER 7: SUMMARY

**NON-NEGOTIABLE WORKFLOW:**

Before any task:
1. ✅ **READ** user request 3 times
2. ✅ **OUTPUT** `<analysis>` block (mandatory)
3. ✅ **OUTPUT** `<thinking>` block with business logic explanation (mandatory)
4. ✅ **ASK** if you cannot explain WHY the code exists
5. ✅ **CHOOSE** applicable golden example(s)
6. ✅ **CODE** → Build → Verify (agents only)
7. ✅ **NEVER GUESS** - always ask when unsure

**If you skip steps 2-4, you are in violation. STOP and restart.**

**Golden Rule:** If you can't explain the business reason for the code change, you don't understand it well enough to make the change. ASK FIRST.

On every mistake: Update this file with a new golden example to prevent recurrence.

---

## LAYER 8: MODEL ORGANIZATION GUIDELINES

### The Golden Rule

**Models/ contains ONLY EF Core entities and enums. Nothing else.**

This rule prevents model bloat, maintains clear separation of concerns, and ensures the codebase remains scalable as it grows.

### Domain-Organized Architecture

SmartFinances uses a **domain-organized structure** for entity models. Entities are grouped by business domain, not by technical type.

```
Models/
├── Plaid/           ← Plaid integration entities (6 entities, 7 enums)
├── Identity/        ← Auth/user entities (3 entities, 1 enum)
├── Transactions/    ← Transaction domain (3 entities)
├── Chat/            ← Chat session entities (2 entities)
├── Budget/          ← Budget tracking (1 entity)
└── Enums/
    ├── Plaid/       ← Plaid-specific enums
    ├── Identity/    ← Auth-specific enums
    └── Shared/      ← Cross-domain enums
```

### Namespace Convention

**Rule:** Namespace MUST match folder path.

```csharp
// Folder: Models/Plaid/PlaidAccount.cs
namespace SmartFinances.Models.Plaid;

// Folder: Models/Enums/Plaid/AccountType.cs
namespace SmartFinances.Models.Enums.Plaid;

// Folder: Models/Identity/User.cs
namespace SmartFinances.Models.Identity;
```

### One Entity per File (STRICT)

```csharp
// ✅ CORRECT: File Models/Plaid/PlaidItem.cs
namespace SmartFinances.Models.Plaid;

public class PlaidItem
{
    public int Id { get; set; }
    // ...
}

// ❌ WRONG: Same file with multiple classes
namespace SmartFinances.Models.Plaid;

public class PlaidItem { }
public class PlaidItemMetadata { }  // ← Create separate file!
```

### What Belongs in Models/

| Type | Belongs? | Location | Example |
|------|----------|----------|---------|
| **EF Core Entity** | ✅ YES | `Models/{Domain}/` | `Transaction.cs` in `Models/Transactions/` |
| **Persisted Enum** | ✅ YES | `Models/Enums/{Domain}/` | `AccountType.cs` in `Models/Enums/Plaid/` |
| **DTO/Request** | ❌ NO | Inline in service | `private record CreateUserRequest(...)` |
| **View Model** | ❌ NO | Component or service | `public record TransactionDisplayView(...)` |
| **Utility Class** | ❌ NO | `Services/` or `Extensions/` | `CategoryParser.cs` in `Services/Plaid/` |
| **Validator** | ❌ NO | `Validators/` | `[EmailDomain]` validation attribute |
| **UI State** | ❌ NO | `Components/` | `LayoutState.cs` in `Components/Layout/` |

### Quick Decision Tree

```
❓ Should this class go in Models/?

1. Is it persisted by EF Core (DbSet<T> in AppDbContext)?
   → YES: Goes in Models/{Domain}/
   → NO: Continue...

2. Is it an enum used by entities?
   → YES: Goes in Models/Enums/{Domain or Shared}/
   → NO: Continue...

3. Is it a DTO, view model, or request/response?
   → YES: Define inline in service/controller, NOT in Models/
   → NO: Continue...

4. Is it a utility, validator, or helper?
   → YES: Goes in Services/, Validators/, or Extensions/
   → NO: Continue...

5. Is it UI state?
   → YES: Goes in Components/
   → NO: You're creating the wrong abstraction. STOP and ask why it exists.
```

### Anti-Patterns (DO NOT DO)

❌ **Multi-class files**
```csharp
// File: Models/Transactions/TransactionModels.cs (contains 3 classes)
// WRONG: Split into separate files
```

❌ **DTOs in Models/**
```csharp
// File: Models/Transactions/GetTransactionResponse.cs
// WRONG: Define inline in service instead
```

❌ **Utilities in Models/**
```csharp
// File: Models/Transactions/TransactionExporter.cs
// WRONG: Should be in Services/Transactions/
```

❌ **Namespace doesn't match folder**
```csharp
// File: Models/Plaid/PlaidAccount.cs
namespace SmartFinances.Data.Models;  // ← WRONG!
// Should be: namespace SmartFinances.Models.Plaid;
```

### Entity Naming

- **File name = Class name** — Always. No abbreviations, no wrappers.
- **Singular nouns** — `Transaction`, not `Transactions`
- **Domain prefix when ambiguous** — `PlaidAccount` (not just `Account`)
- **DTO suffix ONLY for non-persisted types** — And keep them out of Models/

```csharp
// ✅ Correct naming
Models/Transactions/Transaction.cs
Models/Transactions/Merchant.cs
Models/Plaid/PlaidRecurringStream.cs

// ❌ Wrong naming
Models/Transactions/Transactions.cs  (plural)
Models/Transactions/TransactionDto.cs  (DTO shouldn't be here)
Models/Transactions/T.cs  (abbreviation)
```

### Adding a New Domain

**Criteria:** At least 3-5 related entities and clear business ownership.

**Steps:**
1. Create `Models/{NewDomain}/` folder
2. Create `Models/Enums/{NewDomain}/` folder (if needed)
3. Move/create related entities
4. Update namespaces
5. Register DbSet in `AppDbContext.cs`
6. Update this documentation

**Example:** Adding `Models/Bills/` for bill payment tracking
```csharp
namespace SmartFinances.Models.Bills;

public class Bill { }
public class BillPayment { }
public class BillRecurrence { }
```

### Reviewing Model Changes

When reviewing PRs that touch Models/:

1. **New file in Models/?**
   - ✅ Single entity or enum per file?
   - ✅ Filename matches class name?
   - ✅ Namespace matches folder?
   - ✅ Is it persisted or an entity enum?

2. **File moved or renamed?**
   - ✅ Namespace updated everywhere?
   - ✅ All DbSet references updated?
   - ✅ All service imports updated?

3. **Suspicious files?**
   - 🚩 Multi-class file?
   - 🚩 DTO with no behavior?
   - 🚩 Utility class that should be in Services/?
   - 🚩 UI state that should be in Components/?

### For Complete Details

See **[`docs/architecture/models-organization.md`](docs/architecture/models-organization.md)** for:
- Full domain descriptions
- Comprehensive examples
- Migration checklist
- FAQ and troubleshooting
- History and changelog