# 29. Personal Finance Dashboard (.NET + React)

ASP.NET Core and React TypeScript clone for bank CSV import, normalization, categorization rules, AI-assist hooks, budgets, net worth, and monthly report emails.

## What is inside

- Minimal API for CSV import, transaction dedupe, categorization rules, budget alerts, net-worth snapshots, and monthly report generation.
- React dashboard showing budgets, transactions, and import status.
- Docs covering messy file parsing, rules engines, idempotent ingestion, and server-side LLM boundaries.

## Production architecture

- Normalize bank-specific CSV rows into a canonical transaction model.
- Dedupe by deterministic fingerprints after normalization.
- Apply user rules before optional AI categorization.
- Keep LLM calls server-side and reviewable.
