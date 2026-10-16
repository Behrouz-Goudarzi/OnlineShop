namespace OnlineShop.Services.Accounting.Features.Accounts.Queries.GetAccounts;

internal sealed record AccountItem(Guid Id, string Code, string Name, string Type, Guid? ParentId);
