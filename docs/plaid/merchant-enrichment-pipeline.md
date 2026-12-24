# Merchant Enrichment Pipeline

## Status

**Currently disabled.** The enrichment call in `PlaidTransactionSyncService` is commented out pending production Plaid API access. The `/transactions/enrich` endpoint requires a production-authenticated client. The full infrastructure (DB schema, service, caching logic) is in place and ready to enable.

---

## Overview

The merchant enrichment pipeline takes raw transaction descriptions from Plaid sync and resolves them to structured merchant data (canonical name, logo, website, Personal Finance Category). Results are cached by normalized description so each unique description is only sent to Plaid once across all future syncs.

```
Plaid Sync
    │
    ▼
PlaidTransactionSyncService.SyncItemAsync()
    │  (after add/modify applied)
    ▼
PlaidEnrichService.EnrichAndCacheAsync()
    │
    ├── [cache hit]  → set Transaction.MerchantId from EnrichmentCache
    │
    └── [cache miss] → call Plaid /transactions/enrich (production)
                           │
                           ▼
                       upsert Merchant row
                       insert EnrichmentCache row
                       set Transaction.MerchantId
```

---

## DB Schema

### `Merchant`
Stores one row per unique real-world merchant entity.

| Column | Type | Notes |
|--------|------|-------|
| `Id` | int PK | Auto-increment |
| `EntityId` | string (unique) | Plaid's stable merchant identifier, or merchant name as fallback |
| `Name` | string | Canonical merchant name |
| `LogoUrl` | string? | URL to merchant logo |
| `Website` | string? | Merchant website |
| `PfcPrimary` | string? | Plaid PFC primary category, e.g. `"FOOD_AND_DRINK"` |
| `PfcDetailed` | string? | Plaid PFC detailed category, e.g. `"FOOD_AND_DRINK_FAST_FOOD"` |

### `EnrichmentCache`
Maps normalized transaction descriptions to their resolved merchant.

| Column | Type | Notes |
|--------|------|-------|
| `Description` | string PK | Normalized: `Trim().ToUpperInvariant()` |
| `MerchantId` | int FK → Merchant | |

### `Transaction` (modified)
- Added: `MerchantId int?` — FK to `Merchant`
- Added: `Merchant? Merchant` — navigation property
- Removed: flat `Merchant`, `MerchantNameClean`, `LogoUrl`, `Website` string fields

---

## Key Files

| File | Role |
|------|------|
| `Services/Plaid/PlaidEnrichService.cs` | Core enrichment logic — cache lookup, Plaid API call, upsert |
| `Services/Plaid/PlaidTransactionSyncService.cs` | Calls `EnrichAndCacheAsync` post-sync (currently commented out) |
| `Models/Merchant.cs` | Merchant entity |
| `Models/EnrichmentCache.cs` | Description → Merchant cache entity |
| `Pages/App/Debug/Plaid/PlaidEnrich.razor(.cs)` | Debug page — calls raw `EnrichAsync` with sandbox environment |

---

## `PlaidEnrichService` API

### `EnrichAndCacheAsync` (production flow)

```csharp
public async Task EnrichAndCacheAsync(
    IReadOnlyList<Transaction> transactions,
    IDbContextFactory<AppDbContext> dbFactory,
    string environment = "production",
    CancellationToken ct = default)
```

- Normalizes each transaction description (`Trim().ToUpperInvariant()`)
- Batch-queries `EnrichmentCache` for all keys
- Cache hits: sets `transaction.MerchantId` directly — no API call
- Cache misses: calls `EnrichAsync`, upserts `Merchant` rows, inserts `EnrichmentCache` rows, sets `MerchantId`
- Best-effort: exceptions from the Plaid API are swallowed so sync is never blocked

### `EnrichAsync` (raw Plaid call — used by debug page)

```csharp
public async Task<TransactionsEnrichResponse> EnrichAsync(
    IReadOnlyList<ClientProvidedTransaction> transactions,
    string accountType = "depository",
    string environment = "production",
    CancellationToken cancellationToken = default)
```

---

## Enabling in Production

To turn enrichment on:

1. Ensure a production Plaid API key is configured in `appsettings.json` under the production environment entry
2. In `PlaidTransactionSyncService.SyncItemAsync()`, uncomment the enrichment block (search for `TODO: Re-enable`)
3. The enrichment call uses `environment = "production"` by default regardless of the synced item's environment — this is intentional, as `/transactions/enrich` is environment-agnostic

---

## Caching Behavior

- Cache key is the description normalized to `UPPER INVARIANT` with whitespace trimmed
- One `EnrichmentCache` row per unique description — shared across all users and accounts
- `Merchant` rows are deduplicated by `EntityId` (Plaid's stable merchant ID, or merchant name as fallback)
- No TTL or invalidation — merchant data is treated as stable; manual DB cleanup if needed

---

## Debug Page

`/debug/plaid-enrich` lets you test the raw enrichment API against the **sandbox** environment using a fixed set of 25 sample transactions. It bypasses the cache layer entirely and calls `EnrichAsync` directly. Useful for verifying API connectivity and inspecting raw Plaid responses before enabling the production pipeline.
