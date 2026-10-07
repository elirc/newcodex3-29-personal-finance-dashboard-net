# Personal Finance (.NET) Upskill Notes

This is the ASP.NET Core minimal API + React twin of the TypeScript `29-personal-finance-dashboard` ([elirc/newcodex3-29-personal-finance-dashboard](https://github.com/elirc/newcodex3-29-personal-finance-dashboard)). The whole server is [Program.cs](../server/Program.cs) (105 lines). Read it top to bottom, then use this guide. Nothing was run with `dotnet`; framework-default behaviour is marked **(verify)**.

## What Is Actually Here

- Rules ([L10-L15](../server/Program.cs#L10-L15)): `coffee` to Dining, `payroll` to Income, `rent` to Housing. They are global, not per user.
- Budgets ([L16-L20](../server/Program.cs#L16-L20)): Dining 45,000 cents and Housing 250,000 cents for `u-ada`, with **no month**.
- Net worth ([L21-L24](../server/Program.cs#L21-L24)): one snapshot on 2026-07-01, assets 18,400,000 and liabilities 6,200,000 cents.
- `Transaction` is a positional record whose `Category` is redeclared with a setter ([L96-L99](../server/Program.cs#L96-L99)), so import and AI assist can change it in place.
- Bank formats ([L105](../server/Program.cs#L105)): `BankA` reads `Date`, `Description`, `Amount`; `BankB` reads `Posted`, `Merchant`, `Debit` ([L84-L86](../server/Program.cs#L84-L86)).

## Endpoint Map

| Method + path | Lines | Behavior |
| --- | --- | --- |
| `POST /api/imports/csv` | [L26-L40](../server/Program.cs#L26-L40) | Parse, normalize, skip known fingerprints, apply rules, add |
| `POST /api/transactions/{transactionId}/categorize-ai` | [L42-L48](../server/Program.cs#L42-L48) | Overwrite the category with the stub's answer |
| `GET /api/users/{userId}/transactions` | [L50](../server/Program.cs#L50) | The user's transactions, newest first |
| `GET /api/users/{userId}/budgets` | [L52-L60](../server/Program.cs#L52-L60) | Spending per budget category, `Alert` when over |
| `GET /api/users/{userId}/net-worth` | [L62-L63](../server/Program.cs#L62-L63) | `AssetCents - LiabilityCents` per snapshot |
| `POST /api/users/{userId}/monthly-report` | [L65-L66](../server/Program.cs#L65-L66) | Fake job id, status `queued` |

## Trace: Importing A File

`POST /api/imports/csv` with `{ "userId": "u-ada", "bankFormat": ..., "csv": "Date,Description,Amount\n2026-07-03,Coffee Bar,-6.50\n2026-07-03,Coffee Bar,-6.50" }`:

1. `ParseCsv` ([L70-L80](../server/Program.cs#L70-L80)) splits on `\n`, trims lines, drops empty ones, splits the header and each line on `,`, and zips them into dictionaries; missing cells become `""`.
2. `Normalize` ([L82-L90](../server/Program.cs#L82-L90)): `DateOnly.Parse` the date, `decimal.Parse` the amount, `Math.Round(amount * 100, MidpointRounding.AwayFromZero)` to cents (so `-6.505` becomes -651, not -650), fingerprint `userId|date|lower(description)|cents` with SHA-256, and id `txn-` + the first 8 hex characters.
3. Skip if any stored transaction has the same fingerprint ([L33](../server/Program.cs#L33)). The second identical coffee row above is skipped because the first was just added: the same false-duplicate behaviour as the TS twin.
4. Category = first matching rule, else `Needs Review` ([L34](../server/Program.cs#L34)).
5. Response: `imported`, `skippedDuplicates = rows - imported`, and the imported transactions.

## Compared With The TypeScript Twin

| Concern | TypeScript twin | This .NET twin |
| --- | --- | --- |
| CSV parsing | `csv-parse` (quotes handled) | `Split(',')` (quoted commas break the row) |
| Formats | `chase`, `amex`, `generic` with fallbacks | `BankA`, `BankB`, fixed columns, no fallbacks |
| Amount parsing | String split, truncates past 2 decimals, `NaN` on bad input | `decimal.Parse` + `AwayFromZero` rounding; `FormatException` on bad input **(verify culture)** |
| Date parsing | `new Date` (time-zone dependent for slash dates) | `DateOnly.Parse` (culture dependent **(verify)**) |
| Fingerprint | `date|normalizedName|cents`, unique per user in the database | `userId|date|lower(description)|cents`, checked in memory |
| Rules | Per user, priority order, matched on normalized names | Global, list order, case-insensitive substring on the raw description |
| Fallback category | AI (if configured) else `Other` | `Needs Review` |
| Budgets | Per category per month | Per category, compared with **all-time** spending |
| Net worth | Model only | Seeded and readable |
| Identity | `x-user-id` header | `userId` in route or body |

## Findings Worth Discussing

1. **Monthly budgets compare against all-time spending.** `Budget` has no month ([L101](../server/Program.cs#L101)) and the usage query sums every negative transaction in the category ([L56](../server/Program.cs#L56)). After a few months, every budget is "over".
2. **Quoted commas break rows.** `"STARBUCKS, INC"` splits into two cells, the amount column receives `INC"`, and `decimal.Parse` throws, failing the whole import with a 500. Verified the split by porting `ParseCsv`.
3. **No sign normalization for `BankB`.** `BankB` reads a `Debit` column ([L86](../server/Program.cs#L86)). If that bank exports debits as positive numbers (which the column name suggests), its spending is stored as positive amounts and never counts toward budgets, which only sum `AmountCents < 0` ([L56](../server/Program.cs#L56)). Credits from `BankB` are not read at all.
4. **Substring rules over-match.** `rent` matches "Parent Teacher Assoc" and "uTorrent Pro" (verified). Rules are also global, so users cannot customize them.
5. **Short ids collide.** Ids are the first 8 hex characters of the fingerprint ([L89](../server/Program.cs#L89)), 32 bits; by the birthday bound a store of about 77,000 transactions has roughly a 50% chance of two sharing an id, and `FirstOrDefault` then categorizes the wrong one ([L44](../server/Program.cs#L44)).
6. **Input that crashes the import.** An empty CSV makes `lines[0]` throw ([L73](../server/Program.cs#L73)); a missing column throws `KeyNotFoundException` ([L84-L86](../server/Program.cs#L84-L86)); duplicate header names make `ToDictionary` throw ([L78](../server/Program.cs#L78)). All are 500s with no row number. The TS twin at least returns a 400 with the offending row for missing fields and bad dates.
7. **Culture-sensitive parsing.** `DateOnly.Parse` and `decimal.Parse` without a culture use the server's current culture **(verify)**, so `07/03/2026` and `1.234,50` mean different things on different servers. Use `ParseExact` and `CultureInfo.InvariantCulture`.
8. **Fake work.** The AI endpoint labels a keyword check as `server-side-llm-boundary` ([L47](../server/Program.cs#L47)); the report endpoint returns `queued` for nothing ([L66](../server/Program.cs#L66)).
9. **No authorization and unsafe lists.** Any caller can import into, read, or recategorize any user's data; `List<T>` is shared across requests.

## Exercises

Each **Check** runs with `grep` or plain Node; no `dotnet` needed.

1. **Count endpoints.** **Check:** `grep -c "app.Map" server/Program.cs` prints `6`.

2. **Find the missing month.** **Check:** `grep -n "record Budget" server/Program.cs` prints line 101 with fields `UserId`, `Category`, `MonthlyLimitCents` and no period. Sketch the record with a `Month` (`DateOnly` of the first day or a `"yyyy-MM"` string) and the filter you would add at [L56](../server/Program.cs#L56).

3. **Port `ParseCsv` and reproduce Finding 2.**
   ```js
   import test from "node:test";
   import assert from "node:assert/strict";
   function parseCsv(csv) {                                           // Program.cs L70-L80
     const lines = csv.split("\n").map((l) => l.trim()).filter((l) => l.length > 0);
     const headers = lines[0].split(",").map((h) => h.trim());
     return lines.slice(1).map((line) => { const cells = line.split(",");
       return Object.fromEntries(headers.map((h, i) => [h, i < cells.length ? cells[i].trim() : ""])); });
   }
   test("quoted comma", () => {
     const rows = parseCsv('Date,Description,Amount\n2026-07-03,"STARBUCKS, INC",-4.50');
     assert.equal(rows[0].Description, '"STARBUCKS');
     assert.equal(rows[0].Amount, 'INC"');
   });
   ```
   **Check:** `node --test` reports `# pass 1`. Then write a quote-aware splitter and assert the description is `STARBUCKS, INC` and the amount `-4.50`.

4. **Over-matching rules.** **Check:** with `applyRules = (d) => [["coffee","Dining"],["payroll","Income"],["rent","Housing"]].find(([p]) => d.toLowerCase().includes(p))?.[1] ?? null`, `"Parent Teacher Assoc"` and `"uTorrent Pro"` both return `Housing`. Switch to whole-word matching (`new RegExp("\\b" + p + "\\b", "i")`) and assert both return `null` while `"Rent payment"` still returns `Housing`.

5. **Birthday bound.** **Check:** `1 - Math.exp(-(k * (k - 1)) / (2 * 2 ** 32))` for `k = 77000` is between 0.49 and 0.51. Use the full fingerprint (or a GUID) as the id instead.

6. **Per-format sign mapping.** Goal: fix Finding 3 on paper.
   **Check:** your adapter table gives each format its date, description, and amount columns plus a `debitsArePositive` flag (or separate debit and credit columns), and a `BankB` debit of `4.50` becomes `-450` cents.

7. **Monthly budgets.** **Check:** your rewrite of [L52-L60](../server/Program.cs#L52-L60) takes a `month` query parameter, filters transactions to `[first day, first day of next month)` using `DateOnly`, and only compares budgets for that month.

## Interview Prompts Grounded In This Code

- Why did the TypeScript twin reach for a CSV library while this one splits on commas? Use Finding 2.
- Rounding policy for money: compare `MidpointRounding.AwayFromZero` here with the TS twin's truncation of a third decimal.
- What belongs in a transaction fingerprint, and what does including `userId` buy compared with a per-user unique index?
- A "monthly" budget without a month: how would you catch this in code review or with one test?

## Verification Notes

Refined on 2026-10-06. Line references were read from source. Findings 2, 4, and 5 and Exercises 3 to 5 were checked by porting `ParseCsv` and `ApplyRules` to JavaScript and computing the birthday bound (`node --test`, 3 tests passing). The Exercise 1 and 2 greps were run. `dotnet` was not run; **(verify)** items describe expected framework behaviour.
