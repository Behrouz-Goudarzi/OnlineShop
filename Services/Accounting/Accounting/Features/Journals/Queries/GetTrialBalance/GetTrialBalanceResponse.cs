namespace OnlineShop.Services.Accounting.Features.Journals.Queries.GetTrialBalance;

internal sealed record TrialBalanceItem(Guid AccountId, string Code, string Name, string Type, decimal Debit, decimal Credit);
