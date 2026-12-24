# Recurring Transaction Architecture Discussion

**Date:** 2026-04-06  
**Status:** Planning Phase  
**Context:** Designing a unified recurring transaction model to replace snapshot-only Plaid approach

---

## Problem Statement

### Current State: Plaid-Only Snapshot Model

`PlaidRecurringStream` is currently a **snapshot model** tied to Plaid's API responses:

- Belongs to a `PlaidRecurringSnapshot` (timestamped API fetch)
- Contains Plaid's detected metadata: StreamId, Frequency, PredictedNextDate, Status
- Maps to specific TransactionIds in the system
- Has `IsUserModified` flag (line 33) but it's never used

**Key Limitations:**

1. When refreshing from Plaid, you get a completely new snapshot
2. If Plaid drops a stream or changes its mind about frequency, old data becomes stale history
3. No persistence of user corrections
4. User can't manually create recurring transactions that Plaid doesn't detect

### Why This Matters

**Plaid's recurring detection is probabilistic:**
- Requires 180+ days of transaction history
- Misses irregular subscriptions (annual renewals, quarterly payments)
- Can't detect future commitments (newly signed up subscriptions)
- Can drop streams between API calls if confidence level changes

**Users know better:**
- Can instantly identify "this is my Netflix" even without pattern history
- Want to track expected recurring costs for budgeting
- Need to add subscriptions Plaid can't see yet

---

## Proposed Solution: Unified RecurringTransaction Model

### Architecture Approach

**Single source of truth with dual input sources:**

```
Plaid API → PlaidRecurringSyncService → RecurringTransaction (main model)
                                     ↘
                                      PlaidRecurringSnapshot (audit history)

User UI  → RecurringTransactionService → RecurringTransaction (main model)
```

**Pattern alignment:**
- Mirrors existing `PlaidTransactionSyncService` pattern
- PlaidRecurringSnapshot becomes read-only audit trail (like PlaidSyncRecord)
- RecurringTransaction is the active, queryable model

---

## Key Design Decisions

### 1. Matching Strategy: PlaidStreamId as Unique Key

**Chosen approach:**
```csharp
public class RecurringTransaction 
{
    public string? PlaidStreamId { get; set; }  // Null if user-created
    // Update logic: if PlaidStreamId matches, update that record
}
```

**Rejected alternative:** Fuzzy matching (merchant + amount + frequency)  
**Reason:** Too risky — could accidentally merge unrelated subscriptions

---

### 2. Conflict Resolution: Source Tracking

**Three creation paths:**

```csharp
public enum RecurringSource 
{ 
    PlaidDetected,    // Plaid created this, user hasn't touched it
    PlaidUserEdited,  // Plaid created it, user customized Name/Category/etc
    UserCreated       // User created manually, never sync from Plaid
}
```

**Sync rules:**
- `PlaidDetected` records: Fully update from Plaid on every sync
- `PlaidUserEdited` records: Update amount/dates but preserve user's Name/Category customizations
- `UserCreated` records: Never touch (unless PlaidStreamId somehow matches)

---

### 3. Stream Disappearance: Mark as Stale, Don't Delete

**Problem:** Plaid drops a stream from the API  
**Solution:** Don't auto-delete. Mark as potentially stale:

```csharp
public bool? IsPlaidActive { get; set; }  // Null if user-created, true/false if from Plaid

// Sync logic:
// 1. Set all existing PlaidStreamId records to IsPlaidActive = false
// 2. For each incoming stream, set IsPlaidActive = true (create or update)
// 3. Result: Streams Plaid dropped stay in DB but flagged as inactive
// 4. User can review and manually delete or keep them
```

---

### 4. Sync Service Structure

**Same pattern as PlaidTransactionSyncService:**

```csharp
public class PlaidRecurringSyncService
{
    // Top-level: loop through user's Plaid items
    public async Task SyncRecurringAsync(Guid userId, CancellationToken ct)
    {
        var items = await db.PlaidItems.Where(i => i.UserId == userId).ToListAsync(ct);
        foreach (var item in items)
        {
            await SyncItemRecurringAsync(item.Id, ct);
        }
    }
    
    // Per-item: call Plaid API, apply upsert logic
    private async Task SyncItemRecurringAsync(int itemId, CancellationToken ct)
    {
        // 1. Call Plaid API
        // 2. Create PlaidRecurringSnapshot for audit trail
        // 3. Upsert to RecurringTransaction using PlaidStreamId matching
        // 4. Update IsPlaidActive flags
    }
}
```

---

## Final Model Structure

### RecurringTransaction Entity

**Location:** `Models/Transactions/RecurringTransaction.cs`

```csharp
namespace SmartFinances.Models.Transactions;

public class RecurringTransaction
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    
    // Source tracking
    public RecurringSource Source { get; set; }
    public string? PlaidStreamId { get; set; }  // Null if user-created
    public string? PlaidAccountId { get; set; }  // Which Plaid account this came from
    
    // Core metadata (copied from PlaidRecurringStream)
    public string Description { get; set; } = "";
    public string? MerchantName { get; set; }
    public DateOnly FirstDate { get; set; }
    public DateOnly LastDate { get; set; }
    public DateOnly? PredictedNextDate { get; set; }
    public RecurringFrequency Frequency { get; set; }
    public decimal AverageAmount { get; set; }
    public string? AverageAmountCurrency { get; set; }
    public decimal LastAmount { get; set; }
    public string? LastAmountCurrency { get; set; }
    public PersonalFinanceCategory Category { get; set; }
    
    // Status tracking
    public bool IsActive { get; set; } = true;
    public RecurringStreamStatus Status { get; set; }
    public bool? IsPlaidActive { get; set; }  // Null if user-created, true/false if Plaid-sourced
    
    // User customization
    public string? UserNotes { get; set; }  // "Shared Netflix with roommate"
    
    // Audit
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? LastSyncedFromPlaidAt { get; set; }
}

public enum RecurringSource
{
    PlaidDetected,      // Plaid created, user hasn't modified
    PlaidUserEdited,    // Plaid created, user customized
    UserCreated         // User created manually
}
```

---

### Key Differences from PlaidRecurringStream

| PlaidRecurringStream | RecurringTransaction | Reason |
|---------------------|---------------------|---------|
| `SnapshotFk` → tied to specific API call | `UserId` → belongs to user | Main model, not snapshot |
| `StreamId` → Plaid's internal ID | `PlaidStreamId` → nullable reference | Support user-created records |
| `TransactionIds` → list of transaction IDs | *(removed for now)* | Can add later when needed |
| No source tracking | `Source` + `IsPlaidActive` flags | Track creation path + sync state |
| No user fields | `UserNotes`, audit timestamps | Enable user customization |

---

## Implementation Scope

### Phase 1: Foundation (Start Here)

**What to build:**
1. Create `RecurringTransaction` entity
2. Create `RecurringSource` enum (in `Models/Enums/Transactions/` or `Models/Enums/Shared/`)
3. Add DbSet to AppDbContext
4. Create migration
5. Build PlaidRecurringSyncService with upsert logic
6. Keep PlaidRecurringSnapshot as read-only audit trail

**What to defer:**
- TransactionIds linking (can query dynamically later)
- Custom matching patterns (merchant name fuzzy matching, amount tolerance)
- Budget projection features
- User UI for creating/editing recurring transactions

### Phase 2: User Features (Later)

- UI for manually creating recurring transactions
- Edit/delete operations
- "Promote Plaid stream to tracked subscription" workflow
- Transaction linking (show which transactions belong to which recurring charge)

### Phase 3: Advanced (Future)

- Budget forecasting based on recurring transactions
- Alerts for missed/irregular charges
- Custom matching rules for identifying recurring patterns Plaid misses

---

## Trade-offs Analysis

### Pros
✅ Single source of truth for UI queries  
✅ Consistent with Transaction sync pattern  
✅ User edits persist through Plaid refreshes  
✅ Can prune stale Plaid suggestions  
✅ Supports manual subscription tracking  

### Cons
⚠️ More complex sync logic than snapshot-only model  
⚠️ Need clear rules for when to overwrite vs preserve user data  
⚠️ Still maintaining PlaidRecurringSnapshot for audit (additional storage)  

**Verdict:** Trade-offs are justified. This is standard practice in finance apps (YNAB, Copilot Money, Lunch Money all use this pattern).

---

## Why Start Simple

**Initial scope mirrors Plaid fields exactly:**
- ✅ Familiar structure — easy to map during sync
- ✅ User extensibility — `Source` enum handles all three creation paths
- ✅ Sync-friendly — `PlaidStreamId` + `LastSyncedFromPlaidAt` make updates trivial
- ✅ Deletion strategy — `IsPlaidActive` detects stale streams without data loss
- ✅ Future-proof — Can add TransactionIds, custom matching later

**Dropped complexity for v1:**
- No `TransactionIds` array (denormalized cache, complicates updates)
- No custom matching patterns (YAGNI until proven needed)
- No budget projection logic (separate feature)

**Philosophy:** Build the sync foundation first. Add bells and whistles (transaction linking, custom rules, budget features) once the core works.

---

## Next Steps

1. **Create entity + enum** in Models/
2. **Add DbSet** to AppDbContext
3. **Generate migration**
4. **Build PlaidRecurringSyncService** (copy PlaidTransactionSyncService pattern)
5. **Test with existing Plaid data** to validate sync logic
6. **Document sync behavior** in services README

---

## References

- **Related Models:**
  - `src/SmartFinances/Models/Plaid/PlaidRecurringStream.cs` (current snapshot model)
  - `src/SmartFinances/Models/Plaid/PlaidRecurringSnapshot.cs` (audit history)
  - `src/SmartFinances/Models/Transactions/Transaction.cs` (comparable sync pattern)

- **Related Services:**
  - `src/SmartFinances/Services/Plaid/Sync/PlaidTransactionSyncService.cs` (pattern to mirror)
  - `src/SmartFinances/Services/Plaid/Recurring/PlaidRecurringService.cs` (existing fetch logic)

- **Prior Discussion:**
  - Session checkpoint 002: Enrichment Pipeline and Plaid Debugging
  - Context: User discovered Plaid recurring detection returns 0 streams (insufficient historical data)

---

## Service Layer Architecture

### Two-Service Pattern

**RecurringTransactionService** → CRUD operations, business logic  
**PlaidRecurringSyncService** → Sync orchestration (Plaid API → DB)

This mirrors the existing Transaction pattern:
```
TransactionService          → CRUD, queries, business logic
PlaidTransactionSyncService → Sync orchestration
```

**Dependency flow:**
```
PlaidRecurringSyncService
  ↓ (depends on)
RecurringTransactionService
  ↓ (depends on)
AppDbContext
```

**Key principle:** Sync service is orchestration-only. All business logic lives in RecurringTransactionService.

---

### RecurringTransactionService Responsibilities

**Location:** `src/SmartFinances/Services/Transactions/RecurringTransactionService.cs`

**CRUD operations:**
- `GetAllForUserAsync(userId)` → List all recurring transactions
- `GetActiveForUserAsync(userId)` → Only active subscriptions (IsActive = true)
- `GetByIdAsync(id, userId)` → Single record
- `GetByPlaidStreamIdAsync(plaidStreamId)` → Used by sync service to find existing records
- `CreateAsync(userId, dto)` → User creates manual subscription
- `UpdateAsync(id, userId, dto)` → User edits (changes Source to PlaidUserEdited if was PlaidDetected)
- `DeleteAsync(id, userId)` → Soft delete (set IsActive = false)

**Sync helpers:**
- `MarkAllPlaidStreamsInactiveAsync(userId)` → Set all PlaidStreamId records to IsPlaidActive = false (called before sync)
- `UpsertFromPlaidAsync(userId, plaidItemId, plaidStream)` → Create or update from Plaid API response
- `GetStaleStreamCountAsync(userId)` → Count streams where IsPlaidActive = false (called after sync)
- `GetLastSyncTimeAsync(userId)` → Most recent LastSyncedFromPlaidAt timestamp

**Business queries:**
- `GetUpcomingChargesAsync(userId, daysAhead)` → Next 30 days predicted charges for budgeting
- `GetForRecurringAsync(userId, merchantName, firstDate, lastDate)` → Find transactions matching recurring pattern

**Why separate from sync service:**
- UI needs these operations without triggering Plaid syncs
- User-created recurring transactions never touch Plaid
- Sync service should be dumb: "call Plaid, upsert records" — no business logic
- Testable without mocking Plaid client

---

### PlaidRecurringSyncService Behavior

**Location:** `src/SmartFinances/Services/Plaid/Sync/PlaidRecurringSyncService.cs`

**Sync orchestration ONLY:**
- `SyncRecurringAsync(userId, trigger)` → Loop through Plaid items, call Plaid API
- `SyncItemAsync(item, userId, trigger)` → Fetch streams, create snapshot, delegate to RecurringTransactionService for upserts
- `CreateSnapshotAsync(...)` → Create PlaidRecurringSnapshot audit records

---

### Core Sync Flow

```csharp
public async Task<RecurringSyncResult> SyncRecurringAsync(
    Guid userId, 
    string trigger = "Manual", 
    CancellationToken ct = default)
{
    using var op = operationContext.BeginOperation("SyncRecurring");
    logger.LogInformation("Starting recurring sync for user={UserId} trigger={Trigger}", userId, trigger);
    
    await using var db = await dbFactory.CreateDbContextAsync(ct);
    var items = await db.PlaidItems
        .Where(i => i.UserId == userId)
        .ToListAsync(ct);

    if (items.Count == 0)
    {
        logger.LogInformation("No linked Plaid items for user={UserId}", userId);
        return new RecurringSyncResult(0, 0, 0, 0);
    }

    logger.LogInformation("Processing {ItemCount} Plaid item(s)", items.Count);

    // STEP 1: Mark ALL existing Plaid-sourced streams as potentially inactive
    var markedCount = await _recurringService.MarkAllPlaidStreamsInactiveAsync(userId, ct);
    logger.LogDebug("Marked {Count} existing Plaid streams as inactive", markedCount);

    var totalCreated = 0;
    var totalUpdated = 0;
    var totalErrors = 0;
    var totalPlaidStreams = 0;

    // STEP 2: Process each Plaid item
    foreach (var item in items)
    {
        var itemResult = await SyncItemAsync(item, userId, trigger, ct);
        totalCreated += itemResult.Created;
        totalUpdated += itemResult.Updated;
        totalErrors += itemResult.Errors;
        totalPlaidStreams += itemResult.PlaidStreamCount;
    }

    // STEP 3: Count stale streams (IsPlaidActive = false after sync)
    var staleCount = await _recurringService.GetStaleStreamCountAsync(userId, ct);

    logger.LogInformation(
        "Recurring sync completed. user={UserId} created={Created} updated={Updated} stale={Stale} errors={Errors}",
        userId, totalCreated, totalUpdated, staleCount, totalErrors);

    return new RecurringSyncResult(totalCreated, totalUpdated, staleCount, totalErrors);
}
```

---

### Per-Item Sync Logic

```csharp
private async Task<ItemSyncResult> SyncItemAsync(
    PlaidItem item, 
    Guid userId,
    string trigger,
    CancellationToken ct)
{
    logger.LogDebug("Syncing recurring for item={PlaidItemId}", item.PlaidItemId);

    var client = plaidClientFactory.GetClient(item.Environment);
    var startTime = Stopwatch.GetTimestamp();
    
    TransactionsRecurringGetResponse? response = null;
    string? errorMessage = null;
    string? rawJson = null;
    DateTimeOffset? updatedDatetime = null;
    string? requestId = null;

    // STEP 1: Call Plaid API
    try
    {
        var request = new TransactionsRecurringGetRequest
        {
            AccessToken = item.AccessToken,
            Options = new TransactionsRecurringGetRequestOptions
            {
                PersonalFinanceCategoryVersion = PersonalFinanceCategoryVersion.V2
            },
            ShowRawJson = true
        };

        response = await client.TransactionsRecurringGetAsync(request);
        rawJson = response.RawJson;
        updatedDatetime = response.UpdatedDatetime;
        requestId = response.RequestId;

        if (!response.IsSuccessStatusCode || response.Error is not null)
        {
            var code = response.Error?.ErrorCode ?? "unknown_error";
            var message = response.Error?.ErrorMessage ?? "Unknown Plaid error";
            errorMessage = $"[{code}]: {message}";
            logger.LogWarning("Plaid recurring API error. item={PlaidItemId} error={Error}", 
                item.PlaidItemId, errorMessage);
        }
    }
    catch (Exception ex)
    {
        errorMessage = ex.Message;
        logger.LogError(ex, "Exception calling Plaid recurring API. item={PlaidItemId}", item.PlaidItemId);
    }

    var durationMs = Stopwatch.GetElapsedTime(startTime).TotalMilliseconds;

    // STEP 2: Create audit snapshot (even if failed)
    await CreateSnapshotAsync(
        userId, 
        item.Id, 
        item.Environment, 
        updatedDatetime, 
        requestId, 
        rawJson, 
        errorMessage, 
        ct);

    // STEP 3: Early exit if API call failed
    if (response is null || errorMessage is not null)
    {
        logger.LogDebug("Skipping upsert for item={PlaidItemId} due to API error", item.PlaidItemId);
        return new ItemSyncResult(0, 0, 0, 1);
    }

    // STEP 4: Upsert streams via RecurringTransactionService
    var created = 0;
    var updated = 0;
    var allStreams = (response.InflowStreams ?? [])
        .Concat(response.OutflowStreams ?? [])
        .ToList();

    foreach (var stream in allStreams)
    {
        var upsertResult = await _recurringService.UpsertFromPlaidAsync(
            userId, 
            item.Id, 
            stream, 
            ct);

        if (upsertResult.WasCreated) created++;
        else updated++;
    }

    logger.LogInformation(
        "Recurring sync for item={PlaidItemId}. plaid_streams={PlaidCount} created={Created} updated={Updated} duration_ms={DurationMs}",
        item.PlaidItemId, allStreams.Count, created, updated, (long)durationMs);

    return new ItemSyncResult(created, updated, allStreams.Count, 0);
}
```

---

### Snapshot Creation (Audit Trail)

```csharp
private async Task CreateSnapshotAsync(
    Guid userId,
    int itemId,
    PlaidEnvironment environment,
    DateTimeOffset? updatedDatetime,
    string? requestId,
    string? rawJson,
    string? errorMessage,
    CancellationToken ct)
{
    await using var db = await dbFactory.CreateDbContextAsync(ct);
    
    var snapshot = new PlaidRecurringSnapshot
    {
        UserId = userId,
        PlaidItemFk = itemId,
        Environment = environment,
        FetchedAt = DateTimeOffset.UtcNow,
        UpdatedDatetime = updatedDatetime,
        RequestId = requestId,
        RawResponseJson = rawJson,
        ErrorMessage = errorMessage
    };

    db.PlaidRecurringSnapshots.Add(snapshot);
    await db.SaveChangesAsync(ct);
    
    logger.LogDebug("Created recurring snapshot. item_id={ItemId} has_error={HasError}", 
        itemId, errorMessage is not null);
}
```

---

### Key Sync Behavioral Decisions

#### 1. Mark-Then-Update Strategy

**Why:** Detect stale streams without deleting user data

```
Before sync: All Plaid-sourced streams have IsPlaidActive = null/true
↓
Mark phase: Set all to IsPlaidActive = false
↓
Upsert phase: Streams Plaid returns get set back to true
↓
After sync: Streams still false = Plaid dropped them (stale)
```

**User experience:**
- Stale streams stay visible but flagged
- UI can show "Plaid no longer detects this" warning
- User decides: delete or keep (maybe it's seasonal)

---

#### 2. Source Preservation on Update

**Handled by RecurringTransactionService.UpsertFromPlaidAsync():**

```csharp
public async Task<UpsertResult> UpsertFromPlaidAsync(
    Guid userId, 
    int plaidItemId,
    RecurringStream plaidStream, 
    CancellationToken ct)
{
    var existing = await db.RecurringTransactions
        .FirstOrDefaultAsync(r => r.PlaidStreamId == plaidStream.StreamId, ct);

    if (existing is null)
    {
        // CREATE: New stream from Plaid
        var newRecord = MapFromPlaid(userId, plaidItemId, plaidStream);
        newRecord.Source = RecurringSource.PlaidDetected;
        newRecord.IsPlaidActive = true;
        newRecord.CreatedAt = DateTime.UtcNow;
        newRecord.UpdatedAt = DateTime.UtcNow;
        newRecord.LastSyncedFromPlaidAt = DateTime.UtcNow;
        
        db.RecurringTransactions.Add(newRecord);
        await db.SaveChangesAsync(ct);
        return new UpsertResult(true, newRecord.Id);
    }
    else
    {
        // UPDATE: Existing stream
        
        // If user hasn't modified it, update everything
        if (existing.Source == RecurringSource.PlaidDetected)
        {
            existing.Description = plaidStream.Description ?? "";
            existing.MerchantName = plaidStream.MerchantName;
            existing.FirstDate = DateOnly.FromDateTime(plaidStream.FirstDate);
            existing.LastDate = DateOnly.FromDateTime(plaidStream.LastDate);
            existing.PredictedNextDate = plaidStream.LastDate.HasValue 
                ? DateOnly.FromDateTime(plaidStream.LastDate.Value) 
                : null;
            existing.Frequency = MapFrequency(plaidStream.Frequency);
            existing.AverageAmount = plaidStream.AverageAmount.Amount;
            existing.AverageAmountCurrency = plaidStream.AverageAmount.IsoCurrencyCode;
            existing.LastAmount = plaidStream.LastAmount.Amount;
            existing.LastAmountCurrency = plaidStream.LastAmount.IsoCurrencyCode;
            existing.Category = MapCategory(plaidStream.PersonalFinanceCategory);
            existing.Status = MapStatus(plaidStream.Status);
        }
        else if (existing.Source == RecurringSource.PlaidUserEdited)
        {
            // User edited it - only update amounts/dates, preserve Name/Category
            existing.FirstDate = DateOnly.FromDateTime(plaidStream.FirstDate);
            existing.LastDate = DateOnly.FromDateTime(plaidStream.LastDate);
            existing.PredictedNextDate = plaidStream.LastDate.HasValue 
                ? DateOnly.FromDateTime(plaidStream.LastDate.Value) 
                : null;
            existing.AverageAmount = plaidStream.AverageAmount.Amount;
            existing.LastAmount = plaidStream.LastAmount.Amount;
            existing.Status = MapStatus(plaidStream.Status);
            
            // DO NOT update: Description, MerchantName, Frequency, Category
            // User customized these
        }
        else // RecurringSource.UserCreated
        {
            // User created manually - this shouldn't happen (PlaidStreamId collision?)
            logger.LogWarning(
                "PlaidStreamId collision detected. stream_id={StreamId} existing_id={Id}",
                plaidStream.StreamId, existing.Id);
            // Don't touch user-created records
        }
        
        existing.IsPlaidActive = true;
        existing.UpdatedAt = DateTime.UtcNow;
        existing.LastSyncedFromPlaidAt = DateTime.UtcNow;
        
        await db.SaveChangesAsync(ct);
        return new UpsertResult(false, existing.Id);
    }
}
```

---

#### 3. Error Handling Strategy

**Mirror transaction sync pattern:**

- ✅ Create snapshot even if API call fails (audit trail of failure)
- ✅ Log error but don't throw (continue to next item)
- ✅ Track error count in sync result
- ✅ Store `ErrorMessage` in snapshot for debugging

**No rollback:** Each item is independent. One failure doesn't affect others.

---

#### 4. Snapshot Retention

**Current PlaidRecurringService deletes all old snapshots.**

**Recommendation:** Keep last N snapshots per item instead of deleting all.

```csharp
// Before creating new snapshot, delete old ones (keep last 10)
var oldSnapshots = await db.PlaidRecurringSnapshots
    .Where(s => s.PlaidItemFk == itemId)
    .OrderByDescending(s => s.FetchedAt)
    .Skip(10)  // Keep 10 most recent
    .ToListAsync(ct);

db.PlaidRecurringSnapshots.RemoveRange(oldSnapshots);
```

**Why:** Historical snapshots let you debug "why did Plaid drop this stream?" questions.

---

### Sync Result Objects

```csharp
public record RecurringSyncResult(
    int Created,          // New RecurringTransactions created
    int Updated,          // Existing RecurringTransactions updated
    int Stale,            // Streams Plaid no longer detects (IsPlaidActive=false)
    int Errors            // Items that failed API call
);

private record ItemSyncResult(
    int Created,
    int Updated,
    int PlaidStreamCount, // How many streams Plaid returned
    int Errors
);

public record UpsertResult(
    bool WasCreated,      // true = insert, false = update
    int RecordId
);
```

---

## UI Changes Required

### Subscriptions Page Changes

**Location:** `src/SmartFinances.Web/Pages/Finances/Subscriptions.razor` + `.razor.cs`

#### 1. Service Injection

**Before:**
```csharp
[Inject] private PlaidRecurringService PlaidRecurringService { get; set; }
```

**After:**
```csharp
[Inject] private RecurringTransactionService RecurringService { get; set; }
[Inject] private PlaidRecurringSyncService PlaidSyncService { get; set; }
```

---

#### 2. Data Model

**Before:**
```csharp
private List<PlaidRecurringService.RecurringItemSnapshot> _items = [];
private List<PlaidRecurringStream> _streams = [];
```

**After:**
```csharp
private List<RecurringTransaction> _streams = [];
private DateTime? _lastSyncedAt;
// Remove _items entirely
```

---

#### 3. Load Logic

**Before:**
```csharp
var userId = await UserContext.GetCurrentUserIdAsync();
var cache = await PlaidRecurringService.GetLatestForUserAsync(userId);
_items = cache.Items.ToList();
_streams = cache.Streams.ToList();
```

**After:**
```csharp
var userId = await UserContext.GetCurrentUserIdAsync();
_streams = await RecurringService.GetActiveForUserAsync(userId);
_lastSyncedAt = await RecurringService.GetLastSyncTimeAsync(userId);
```

---

#### 4. Refresh Logic

**Before:**
```csharp
var cache = await PlaidRecurringService.RefreshAsync(userId);
_items = cache.Items.ToList();
_streams = cache.Streams.ToList();
```

**After:**
```csharp
// Trigger Plaid sync
await PlaidSyncService.SyncRecurringAsync(userId, trigger: "Manual");

// Reload from database
_streams = await RecurringService.GetActiveForUserAsync(userId);
_lastSyncedAt = DateTime.UtcNow;
```

---

#### 5. Computed Properties

**Before:**
```csharp
private string LastRefreshedText =>
    _items.Count == 0 ? "Never" : _items.Max(i => i.FetchedAt).ToLocalTime().ToString("MMM d, yyyy h:mm tt");

private int ItemCount => _items.Count;
private int TotalStreamCount => _streams.Count;
```

**After:**
```csharp
private string LastRefreshedText =>
    _lastSyncedAt is null ? "Never" : _lastSyncedAt.Value.ToLocalTime().ToString("MMM d, yyyy h:mm tt");

private int TotalStreamCount => _streams.Count;
// Remove ItemCount
```

---

#### 6. DataTable Type Changes

**Before:**
```razor
<DataTable @ref="_tableRef"
           T="PlaidRecurringStream"
           Items="GetFilteredStreams().ToList()"
```

**After:**
```razor
<DataTable @ref="_tableRef"
           T="RecurringTransaction"
           Items="GetFilteredStreams().ToList()"
```

**Cascade to all column definitions:**
- `DataTableColumn T="PlaidRecurringStream"` → `T="RecurringTransaction"`
- `private DataTable<PlaidRecurringStream>?` → `private DataTable<RecurringTransaction>?`

---

#### 7. New UI Features

**Add Source Column (show Plaid vs User-created):**

```razor
<DataTableColumn T="RecurringTransaction" Title="SOURCE" Field="@(s => s.Source)" Sortable="false">
    <CellTemplate Context="stream">
        @{
            var sourceText = stream.Source switch
            {
                RecurringSource.PlaidDetected => "Plaid",
                RecurringSource.PlaidUserEdited => "Plaid (edited)",
                RecurringSource.UserCreated => "Manual",
                _ => "Unknown"
            };
            var sourceClass = stream.Source == RecurringSource.UserCreated
                ? "bg-purple-500/20 text-purple-400 border-purple-500/30"
                : "bg-muted/50 text-muted-foreground border-border";
        }
        <span class="inline-flex items-center px-2 py-1 rounded text-xs font-medium border @sourceClass">
            @sourceText
        </span>
    </CellTemplate>
</DataTableColumn>
```

**Update Status Column (flag stale Plaid streams):**

```razor
<DataTableColumn T="RecurringTransaction" Title="STATUS" Field="@(s => s.Status)" Sortable="false">
    <CellTemplate Context="stream">
        @{
            var isStale = stream.IsPlaidActive == false;
            var statusClass = isStale
                ? "bg-orange-500/20 text-orange-400 border-orange-500/30"
                : stream.IsActive 
                    ? "bg-blue-500/20 text-blue-400 border-blue-500/30"
                    : "bg-slate-500/20 text-slate-400 border-slate-500/30";
            var statusText = isStale ? "Stale" : stream.IsActive ? "Active" : stream.Status.ToString();
        }
        <span class="inline-flex items-center px-3 py-1 rounded text-xs font-medium border @statusClass">
            @statusText
            @if (isStale)
            {
                <span class="ml-1 text-[10px]">(not in latest Plaid sync)</span>
            }
        </span>
    </CellTemplate>
</DataTableColumn>
```

**Add "Create Subscription" Button:**

```razor
<div class="flex gap-4">
    <Button Variant="@Variant.Default"
            OnClick="CreateNewAsync">
        <LuPlus class="size-4" />
        <span>Add Subscription</span>
    </Button>
    
    <Button Variant="@Variant.Outline"
            Class="h-auto hover:text-primary"
            OnClick="RefreshAsync"
            State="@(_isRefreshing ? ButtonState.Loading : null)">
        <LuRefreshCw class="size-4" />
    </Button>
</div>
```

```csharp
private Task CreateNewAsync()
{
    // TODO: Open sheet/modal for creating manual subscription
    NavigationManager.NavigateTo("/subscriptions/new");
    return Task.CompletedTask;
}
```

---

### RecurringTransactionView.razor Changes

**Location:** `src/SmartFinances.Web/Pages/Finances/Views/RecurringTransactionView.razor`

#### 1. Service Injection

**Before:**
```csharp
[Inject] PlaidRecurringService RecurringService { get; set; }
```

**After:**
```csharp
[Inject] RecurringTransactionService RecurringService { get; set; }
```

---

#### 2. Data Model

**Before:**
```csharp
private PlaidRecurringStream? _stream;
```

**After:**
```csharp
private RecurringTransaction? _stream;
```

---

#### 3. Load Logic

**Before:**
```csharp
_stream = await RecurringService.GetStreamByIdAsync(userId, StreamId);
```

**After:**
```csharp
_stream = await RecurringService.GetByPlaidStreamIdAsync(userId, StreamId);
```

---

#### 4. Transaction Lookup

**Current approach (lines 196-200):**
```csharp
if (_stream.TransactionIds.Count > 0)
{
    _transactions = await TransactionService.GetByPlaidTransactionIdsAsync(userId, _stream.TransactionIds);
}
```

**Recommended approach (dynamic query, no TransactionIds field needed):**
```csharp
if (_stream != null)
{
    _transactions = await TransactionService.GetForRecurringAsync(
        userId, 
        _stream.MerchantName, 
        _stream.FirstDate, 
        _stream.LastDate);
}
```

**Why:** Removes denormalized `TransactionIds` array from model. Queries transactions on-the-fly by merchant/date range.

---

### New Component: SubscriptionEditor

**Location:** `src/SmartFinances.Web/Components/Sheets/SubscriptionEditorSheet.razor`

**Purpose:** Sheet/modal for creating and editing manual subscriptions.

**Features needed:**
- Input fields: Description, MerchantName, Category, Frequency, ExpectedAmount, NextDueDate
- Save button → calls `RecurringTransactionService.CreateAsync()` or `UpdateAsync()`
- Cancel button → closes sheet
- Validation: Required fields, amount > 0, valid date

**Out of scope for Phase 1:** Transaction linking, custom matching patterns, budget forecasting.

---

### Summary of UI Changes

| Component | What Changes |
|-----------|-------------|
| **Subscriptions.razor** | Change DataTable type params, add Source/Stale columns, add Create button |
| **Subscriptions.razor.cs** | Inject RecurringTransactionService + PlaidRecurringSyncService, change `_streams` type, update load/refresh logic, remove `_items` |
| **RecurringTransactionView.razor** | Change `_stream` type, update transaction lookup to dynamic query |
| **New: SubscriptionEditorSheet.razor** | Create sheet/modal for adding/editing manual subscriptions |

**Key benefit:** UI becomes cleaner. No more `_items` tracking, no more snapshot complexity. Just query `RecurringTransaction` directly.

---

## Registration

**Add to `Program.cs` or `PlaidConfiguration.cs`:**

```csharp
builder.Services
    .AddScoped<RecurringTransactionService>()
    .AddScoped<PlaidRecurringSyncService>();
```
