**Problem Summary**
Most authentication implementations suffer from "Identity Fragmentation," where a single user creates multiple disconnected accounts by logging in via different providers (Google, Microsoft, GitHub) using the same email. In a budgeting app, this is critical because it splits transaction history across "ghost" accounts, leading to data loss and user confusion.

---

**Execution Plan**

1. **Schema Refactoring (The Identity Split)**
* **Detach Authentication from Profile:** Move provider-specific data (IDs, provider names) out of the main `User` table.
* **Create `UserIdentities` Table:**
* `Id`: Primary Key.
* `UserId`: Foreign Key linking to the central `Users` table.
* `Provider`: String (e.g., "Google", "Microsoft").
* `ProviderKey`: The unique identifier (`sub` or `uid`) from the OAuth payload.


* **Maintain `Users` Table:** This becomes the "Profile" bucket containing the internal `UserId`, `PrimaryEmail`, and your application-specific budget data.


2. **The "Lookup-Link-Create" Logic**
* **Step 1: Identity Check:** When a user logs in, search `UserIdentities` by `Provider` + `ProviderKey`. If found, log them into the associated `UserId`.
* **Step 2: Email Match (The Linker):** If no identity exists, search the `Users` table for the incoming `email`.
* *Security Constraint:* Only proceed if the OAuth response includes `email_verified: true`.


* **Step 3: Account Merging:** If a verified email matches an existing user, create a new row in `UserIdentities` mapping this new provider to the existing `UserId`.
* **Step 4: Provisioning:** If no identity or email matches, create a new `User` record first, then create the initial `UserIdentity` link.


3. **Implementation Details (C# / Blazor)**
* **Middleware/Service:** Create an `IIdentityResolver` service in your Blazor backend to intercept OAuth callbacks and run the logic above before issuing your app's JWT or Cookie.
* **Conflict Handling:** If a user tries to link a provider where the email is *not* verified, trigger a "Magic Link" email to the existing account holder to authorize the merge manually.


4. **Data Cleanup (The Migration)**
* **Scan for Duplicates:** Query your current database for rows sharing the same `email`.
* **Re-parenting:** Update all Foreign Keys in your `Transactions` and `Categories` tables to point to a single "Master" `UserId`.
* **Consolidation:** Delete the duplicate "ghost" user rows once their data and identities have been moved to the master record.



**Would you like me to generate the Entity Framework Core configurations and the `IdentityResolver` class to handle this logic?**