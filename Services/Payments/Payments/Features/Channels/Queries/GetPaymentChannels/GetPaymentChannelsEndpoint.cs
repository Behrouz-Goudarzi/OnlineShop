using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
namespace OnlineShop.Services.Payments.Features.Channels.Queries.GetPaymentChannels;
internal static class GetPaymentChannelsEndpoint { internal static IEndpointRouteBuilder MapGetPaymentChannelsEndpoint(this IEndpointRouteBuilder endpoints){endpoints.MapGet("/api/payments/channels",async(IPaymentsDbContext db,CancellationToken ct)=>Results.Ok(await GetPaymentChannelsHandler.HandleAsync(db,ct)));return endpoints;} }
