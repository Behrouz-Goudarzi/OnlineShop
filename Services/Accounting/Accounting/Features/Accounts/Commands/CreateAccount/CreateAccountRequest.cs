using OnlineShop.Services.Accounting.Domain.Accounts.Enumerations;

namespace OnlineShop.Services.Accounting.Features.Accounts.Commands.CreateAccount;

internal sealed record CreateAccountRequest(string Code, string Name, AccountType Type, Guid? ParentId = null);
