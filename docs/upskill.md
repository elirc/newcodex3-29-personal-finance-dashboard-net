# Personal Finance Dashboard Upskill Notes

## Core patterns

- Parse bank CSVs through format-specific adapters into one canonical model.
- Dedupe after normalization using deterministic fingerprints.
- Apply user categorization rules before optional AI suggestions.
- Store budgets by category and period.
- Generate monthly reports from saved aggregates or repeatable queries.

## Production checklist

- Never trust CSV headers without mapping validation.
- Keep raw import files or row hashes for audit.
- Make ingestion idempotent.
- Run LLM categorization server-side and store confidence/reasoning.
- Alert only after respecting notification preferences.

## Interview prompts

- Why is raw-row dedupe weaker than normalized dedupe?
- How would you handle two banks with opposite debit signs?
- What should a rules engine do before calling an LLM?
- How would you backfill categories after rules change?
