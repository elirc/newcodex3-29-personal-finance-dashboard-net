# 29. Personal Finance Dashboard (.NET + React)

ASP.NET Core minimal API and React TypeScript twin of the finance dashboard in [elirc/newcodex3-29-personal-finance-dashboard](https://github.com/elirc/newcodex3-29-personal-finance-dashboard): CSV import in two bank formats, normalization to integer cents, SHA-256 fingerprint dedupe, rule-based categorization, an AI-assist endpoint stub, budget usage, net-worth snapshots, and a monthly-report placeholder.

## What is actually inside

- **One server file.** [server/Program.cs](server/Program.cs) (105 lines): six endpoints, a hand-written CSV splitter, a normalizer, and the model types. In-memory seed: three global rules (`coffee`, `payroll`, `rent`), two budgets and one net-worth snapshot for `u-ada`; no transactions until you import.
- **No packages.** [PersonalFinance.Api.csproj](server/PersonalFinance.Api.csproj) targets `net8.0` with only the Web SDK: no CSV library, no database, no LLM, no email.
- **AI assist is a stub** that returns `Transportation` for descriptions containing "uber" and `Needs Review` otherwise. The monthly report endpoint returns a made-up job id.
- **The React client is a static mock** with hard-coded totals; it never calls the API.

## Running it

Not run for this guide. With the .NET 8 SDK, `dotnet run --project server` should start the API. The client is a standalone Vite package whose `tsconfig.json` extends `../../../tsconfig.base.json` from the parent monorepo [elirc/newcodex3](https://github.com/elirc/newcodex3).

## Production direction (not implemented here)

- Format-specific adapters that map bank CSVs into one canonical transaction model, with mapping validation.
- Deterministic fingerprints after normalization; user rules before optional, server-side, reviewable LLM categorization.
- Budgets by category and period; monthly reports from repeatable queries.

[docs/upskill.md](docs/upskill.md) walks every endpoint with line references, lists verified defects, compares this twin with the TypeScript one, and gives exercises with Checks that run without `dotnet`.
