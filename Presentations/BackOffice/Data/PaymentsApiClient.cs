using System.Net.Http.Json;
using System.Text.Json;
namespace BackOffice.Data;
public sealed class PaymentsApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public async Task<IReadOnlyList<PaymentChannelItem>> GetChannelsAsync(CancellationToken ct=default)=>await http.GetFromJsonAsync<IReadOnlyList<PaymentChannelItem>>("api/payments/channels",Json,ct)??[];
    public Task CreateChannelAsync(CreatePaymentChannelRequest request,CancellationToken ct=default)=>Send(HttpMethod.Post,"api/payments/channels",request,ct);
    private async Task Send(HttpMethod method,string url,object value,CancellationToken ct){using var request=new HttpRequestMessage(method,url){Content=JsonContent.Create(value,options:Json)};using var response=await http.SendAsync(request,ct);if(!response.IsSuccessStatusCode)throw new InvalidOperationException(await response.Content.ReadAsStringAsync(ct));}
}
public sealed record PaymentChannelItem(Guid Id,string Name,string Kind,string? Provider,string? TerminalName,Guid AccountingAccountId);
public sealed record CreatePaymentChannelRequest(string Name,int Kind,string? Provider,string? TerminalName,Guid AccountingAccountId);
