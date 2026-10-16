using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;
namespace OnlineShop.Services.Payments.Features.Channels.Commands.CreatePaymentChannel;
internal static class CreatePaymentChannelEndpoint { internal static IEndpointRouteBuilder MapCreatePaymentChannelEndpoint(this IEndpointRouteBuilder endpoints){endpoints.MapPost("/api/payments/channels",CreatePaymentChannelHandler.HandleAsync).WithName("CreatePaymentChannel").AddEndpointFilter<ValidationEndpointFilter<CreatePaymentChannelRequest>>();return endpoints;} }
