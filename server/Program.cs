using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var transactions = new List<Transaction>();
var rules = new List<CategoryRule>
{
    new("rule-1", "coffee", "Dining"),
    new("rule-2", "payroll", "Income"),
    new("rule-3", "rent", "Housing")
};
var budgets = new List<Budget>
{
    new("u-ada", "Dining", 45000),
    new("u-ada", "Housing", 250000)
};
var netWorth = new List<NetWorthSnapshot>
{
    new("u-ada", new DateOnly(2026, 7, 1), 18400000, 6200000)
};

app.MapPost("/api/imports/csv", (ImportCsvRequest request) =>
{
    var rows = ParseCsv(request.Csv);
    var imported = new List<Transaction>();
    foreach (var row in rows)
    {
        var normalized = Normalize(request.UserId, request.BankFormat, row);
        if (transactions.Any(item => item.Fingerprint == normalized.Fingerprint)) continue;
        normalized.Category = ApplyRules(normalized.Description) ?? "Needs Review";
        transactions.Add(normalized);
        imported.Add(normalized);
    }

    return Results.Ok(new { imported = imported.Count, skippedDuplicates = rows.Count - imported.Count, transactions = imported });
});

app.MapPost("/api/transactions/{transactionId}/categorize-ai", (string transactionId) =>
{
    var transaction = transactions.FirstOrDefault(item => item.Id == transactionId);
    if (transaction is null) return Results.NotFound();
    transaction.Category = AiAssistCategory(transaction.Description);
    return Results.Ok(new { transaction, model = "server-side-llm-boundary" });
});

app.MapGet("/api/users/{userId}/transactions", (string userId) => Results.Ok(transactions.Where(item => item.UserId == userId).OrderByDescending(item => item.PostedOn)));

app.MapGet("/api/users/{userId}/budgets", (string userId) =>
{
    var usage = budgets.Where(budget => budget.UserId == userId).Select(budget =>
    {
        var spent = transactions.Where(item => item.UserId == userId && item.Category == budget.Category && item.AmountCents < 0).Sum(item => Math.Abs(item.AmountCents));
        return new BudgetUsage(budget.Category, budget.MonthlyLimitCents, spent, spent > budget.MonthlyLimitCents);
    });
    return Results.Ok(usage);
});

app.MapGet("/api/users/{userId}/net-worth", (string userId) =>
    Results.Ok(netWorth.Where(item => item.UserId == userId).Select(item => new { item.AsOf, netWorthCents = item.AssetCents - item.LiabilityCents })));

app.MapPost("/api/users/{userId}/monthly-report", (string userId) =>
    Results.Ok(new { userId, emailJob = $"monthly-report-{Guid.NewGuid():N}", status = "queued" }));

app.Run();

static List<Dictionary<string, string>> ParseCsv(string csv)
{
    var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    var headers = lines[0].Split(',').Select(header => header.Trim()).ToArray();
    return lines.Skip(1).Select(line =>
    {
        var cells = line.Split(',');
        return headers.Select((header, index) => new { header, value = index < cells.Length ? cells[index].Trim() : "" })
            .ToDictionary(item => item.header, item => item.value);
    }).ToList();
}

Transaction Normalize(string userId, BankFormat format, Dictionary<string, string> row)
{
    var postedOn = DateOnly.Parse(format == BankFormat.BankA ? row["Date"] : row["Posted"]);
    var description = format == BankFormat.BankA ? row["Description"] : row["Merchant"];
    var amount = decimal.Parse(format == BankFormat.BankA ? row["Amount"] : row["Debit"]);
    var cents = (int)Math.Round(amount * 100, MidpointRounding.AwayFromZero);
    var fingerprint = Fingerprint($"{userId}|{postedOn}|{description.ToLowerInvariant()}|{cents}");
    return new Transaction($"txn-{fingerprint[..8]}", userId, postedOn, description, cents, "Uncategorized", fingerprint);
}

string? ApplyRules(string description) => rules.FirstOrDefault(rule => description.Contains(rule.Pattern, StringComparison.OrdinalIgnoreCase))?.Category;
static string AiAssistCategory(string description) => description.Contains("uber", StringComparison.OrdinalIgnoreCase) ? "Transportation" : "Needs Review";
static string Fingerprint(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

record Transaction(string Id, string UserId, DateOnly PostedOn, string Description, int AmountCents, string Category, string Fingerprint)
{
    public string Category { get; set; } = Category;
}
record CategoryRule(string Id, string Pattern, string Category);
record Budget(string UserId, string Category, int MonthlyLimitCents);
record BudgetUsage(string Category, int LimitCents, int SpentCents, bool Alert);
record NetWorthSnapshot(string UserId, DateOnly AsOf, int AssetCents, int LiabilityCents);
record ImportCsvRequest(string UserId, BankFormat BankFormat, string Csv);
enum BankFormat { BankA, BankB }
