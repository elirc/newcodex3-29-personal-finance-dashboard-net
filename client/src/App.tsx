const transactions = [
  { description: "Coffee Bar", category: "Dining", amount: -650 },
  { description: "Payroll", category: "Income", amount: 520000 },
  { description: "Rent", category: "Housing", amount: -245000 }
];

const money = (cents: number) => new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" }).format(cents / 100);

export default function App() {
  return (
    <main>
      <header>
        <h1>Finance Dashboard</h1>
        <p>CSV import, dedupe, rules, budgets, net worth, and report emails.</p>
      </header>

      <section className="summary">
        <article><span>Net worth</span><strong>{money(12200000)}</strong></article>
        <article><span>Dining budget</span><strong>{money(31250)} / {money(45000)}</strong></article>
        <article><span>Import</span><strong>12 imported, 3 duplicates</strong></article>
      </section>

      <section className="transactions">
        {transactions.map((transaction) => (
          <article key={transaction.description}>
            <div>
              <strong>{transaction.description}</strong>
              <span>{transaction.category}</span>
            </div>
            <strong>{money(transaction.amount)}</strong>
          </article>
        ))}
      </section>
    </main>
  );
}
