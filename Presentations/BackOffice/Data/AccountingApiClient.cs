using System.Net.Http.Json;
using System.Text.Json;

namespace BackOffice.Data;

public sealed class AccountingApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<AccountingAccount>> GetAccountsAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<AccountingAccount>>("api/accounting/accounts", Json, ct) ?? [];

    public Task CreateAccountAsync(CreateAccountingAccount request, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/accounting/accounts", request, ct);

    public Task CreateJournalEntryAsync(CreateAccountingJournalEntry request, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/accounting/journal-entries", request, ct);

    public async Task<IReadOnlyList<AccountingTrialBalanceItem>> GetTrialBalanceAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<IReadOnlyList<AccountingTrialBalanceItem>>("api/accounting/trial-balance", Json, ct) ?? [];

    private async Task SendAsync(HttpMethod method, string url, object value, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(value, options: Json) };
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await response.Content.ReadAsStringAsync(ct));
    }
}

public sealed record AccountingAccount(Guid Id, string Code, string Name, string Type, Guid? ParentId);
public sealed record CreateAccountingAccount(string Code, string Name, int Type, Guid? ParentId = null);
public sealed record CreateAccountingJournalEntry(DateOnly Date, string Description, IReadOnlyList<AccountingJournalLine> Lines, bool Post = false);
public sealed record AccountingJournalLine(Guid AccountId, decimal Debit, decimal Credit, string? Description = null);
public sealed record AccountingTrialBalanceItem(Guid AccountId, string Code, string Name, string Type, decimal Debit, decimal Credit);
