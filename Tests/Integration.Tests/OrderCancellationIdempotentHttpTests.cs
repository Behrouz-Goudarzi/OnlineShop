using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Contracts;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class OrderCancellationIdempotentHttpTests
{
    private string _connectionString = string.Empty;
    private string _database = string.Empty;

    [LocalDbMigrationFact]
    public async Task Endpoint_registration_matches_the_feature_flag_and_keeps_the_legacy_route()
    {
        using var disabledFactory = CreateFactory(enabled: false);
        await AssertFreshLocalDatabaseAsync();
        using var disabledClient = disabledFactory.CreateClient();
        using var disabledWarmup = await disabledClient.GetAsync("/api/catalog/categories");
        Assert.True(disabledWarmup.IsSuccessStatusCode);
        var disabledRoutes = CancellationPostRoutes(disabledFactory);
        Assert.Empty(disabledRoutes.V2);
        Assert.Single(disabledRoutes.Legacy);
        Assert.Empty(CancellationReceiptGetRoutes(disabledFactory));

        using var queryOnlyFactory = CreateFactory(enabled: false, receiptQueryEnabled: true);
        await AssertFreshLocalDatabaseAsync();
        using var queryOnlyClient = queryOnlyFactory.CreateClient();
        using var queryOnlyWarmup = await queryOnlyClient.GetAsync("/api/catalog/categories");
        Assert.True(queryOnlyWarmup.IsSuccessStatusCode);
        Assert.Single(CancellationReceiptGetRoutes(queryOnlyFactory));
        var queryOnlyPostRoutes = CancellationPostRoutes(queryOnlyFactory);
        Assert.Empty(queryOnlyPostRoutes.V2);
        Assert.Single(queryOnlyPostRoutes.Legacy);

        using var enabledFactory = CreateFactory(enabled: true);
        await AssertFreshLocalDatabaseAsync();
        using var enabledClient = enabledFactory.CreateClient();
        using var enabledWarmup = await enabledClient.GetAsync("/api/catalog/categories");
        Assert.True(enabledWarmup.IsSuccessStatusCode);
        var enabledRoutes = CancellationPostRoutes(enabledFactory);
        Assert.Single(enabledRoutes.V2);
        Assert.Single(enabledRoutes.Legacy);
        Assert.Empty(CancellationReceiptGetRoutes(enabledFactory));
    }

    private static (RouteEndpoint[] V2, RouteEndpoint[] Legacy) CancellationPostRoutes(TestApiFactory factory)
    {
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods
                .Contains("POST", StringComparer.OrdinalIgnoreCase) == true)
            .ToArray();
        return (
            endpoints.Where(endpoint => endpoint.RoutePattern.RawText ==
                "/api/v2/orders/{orderId:guid}/cancel-lines").ToArray(),
            endpoints.Where(endpoint => endpoint.RoutePattern.RawText ==
                "/api/orders/{orderId:guid}/cancel-lines").ToArray());
    }

    private static RouteEndpoint[] CancellationReceiptGetRoutes(TestApiFactory factory) =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText ==
                "/api/v2/orders/{orderId:guid}/cancellation-receipt"
                && endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods
                    .Contains("GET", StringComparer.OrdinalIgnoreCase) == true)
            .ToArray();

    [LocalDbMigrationFact]
    public async Task BackOffice_retries_the_same_http_intent_and_reports_inventory_separately()
    {
        using var factory = CreateFactory(enabled: true);
        await AssertFreshLocalDatabaseAsync();
        using var anonymous = factory.CreateClient();
        using var backOffice = await LoginBackOfficeAsync(factory, anonymous);
        using var operatorIdentity = await backOffice.GetAsync("/api/auth/me");
        Assert.True(operatorIdentity.IsSuccessStatusCode);
        var initiatingOperatorId = Guid.Parse((await JsonAsync(operatorIdentity)).GetProperty("id").GetString()!);

        var productId = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var key1 = Guid.NewGuid().ToString("D");
        var reason = "HTTP partial cancellation";
        factory.LoseNextCancellationRestockResponse();

        using var uncertainRequest = CreateRequest(order.OrderId, order.LineId, 1m, [key1], reason);
        using var uncertainResponse = await backOffice.SendAsync(uncertainRequest);
        Assert.Equal(HttpStatusCode.Accepted, uncertainResponse.StatusCode);
        var uncertainBody = await JsonAsync(uncertainResponse);
        Assert.True(uncertainBody.GetProperty("cancellationApplied").GetBoolean());
        Assert.False(uncertainBody.GetProperty("restockConfirmed").GetBoolean());
        Assert.Equal("restock_pending", uncertainBody.GetProperty("code").GetString());
        Assert.Contains("same Idempotency-Key and body", uncertainBody.GetProperty("retryInstruction").GetString(),
            StringComparison.OrdinalIgnoreCase);
        var operationId = uncertainBody.GetProperty("operationId").GetGuid();

        var beforeRetry = await ReadOrderAsync(factory, order.OrderId);
        Assert.Equal(1m, beforeRetry.CanceledQuantity);
        Assert.Equal(1, beforeRetry.CancellationEvents);
        var storedOperation = Assert.Single(beforeRetry.Operations);
        Assert.Equal(operationId, storedOperation.OperationId);
        Assert.Equal(initiatingOperatorId, storedOperation.InitiatedByUserId);
        Assert.Null(storedOperation.InventoryRestockConfirmedAt);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(1m, await SumInventoryRestockAsync(operationId));

        using var replayByOtherOperator = await LoginBackOfficeAsync(factory, anonymous,
            "admin@onlineshop.local");
        using var retryRequest = CreateRequest(order.OrderId, order.LineId, 1m, [key1], reason);
        using var retryResponse = await replayByOtherOperator.SendAsync(retryRequest);
        Assert.Equal(HttpStatusCode.OK, retryResponse.StatusCode);
        var retryBody = await JsonAsync(retryResponse);
        Assert.Equal(operationId, retryBody.GetProperty("operationId").GetGuid());
        Assert.True(retryBody.GetProperty("cancellationApplied").GetBoolean());
        Assert.True(retryBody.GetProperty("restockConfirmed").GetBoolean());
        var afterRetry = await ReadOrderAsync(factory, order.OrderId);
        Assert.Equal(1m, afterRetry.CanceledQuantity);
        Assert.Equal(1, afterRetry.CancellationEvents);
        var replayedOperation = Assert.Single(afterRetry.Operations);
        Assert.Equal(operationId, replayedOperation.OperationId);
        Assert.Equal(initiatingOperatorId, replayedOperation.InitiatedByUserId);
        Assert.NotNull(replayedOperation.InventoryRestockConfirmedAt);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(operationId));
        Assert.Equal(1m, await SumInventoryRestockAsync(operationId));

        var callsBeforeConcurrent = factory.CancellationRestockCalls;
        var key2 = Guid.NewGuid().ToString("D");
        using var concurrentRequestA = CreateRequest(order.OrderId, order.LineId, 1m, [key2], reason);
        using var concurrentRequestB = CreateRequest(order.OrderId, order.LineId, 1m, [key2], reason);
        var concurrentResponses = await Task.WhenAll(backOffice.SendAsync(concurrentRequestA),
            backOffice.SendAsync(concurrentRequestB));
        try
        {
            Assert.All(concurrentResponses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
            var concurrentBodies = await Task.WhenAll(concurrentResponses.Select(JsonAsync));
            var secondOperationId = concurrentBodies[0].GetProperty("operationId").GetGuid();
            Assert.NotEqual(operationId, secondOperationId);
            Assert.All(concurrentBodies, body =>
            {
                Assert.Equal(secondOperationId, body.GetProperty("operationId").GetGuid());
                Assert.True(body.GetProperty("restockConfirmed").GetBoolean());
            });
            var afterConcurrent = await ReadOrderAsync(factory, order.OrderId);
            Assert.Equal(2m, afterConcurrent.CanceledQuantity);
            Assert.Equal(2, afterConcurrent.CancellationEvents);
            Assert.Equal(2, afterConcurrent.Operations.Count);
            Assert.All(afterConcurrent.Operations, item => Assert.NotNull(item.InventoryRestockConfirmedAt));
            Assert.Equal(1L, await CountInventoryReceiptsAsync(secondOperationId));
            Assert.Equal(2m, await SumInventoryRestockForProductAsync(productId));
            Assert.InRange(factory.CancellationRestockCalls - callsBeforeConcurrent, 1, 2);

            var callsBeforeConflict = factory.CancellationRestockCalls;
            using var changedBody = CreateRequest(order.OrderId, order.LineId, 2m, [key2], reason);
            using var conflictResponse = await backOffice.SendAsync(changedBody);
            Assert.Equal(HttpStatusCode.Conflict, conflictResponse.StatusCode);
            var conflictBody = await JsonAsync(conflictResponse);
            Assert.Equal("idempotency_conflict", conflictBody.GetProperty("code").GetString());
            Assert.False(conflictBody.GetProperty("cancellationApplied").GetBoolean());
            Assert.Equal(callsBeforeConflict, factory.CancellationRestockCalls);
            var afterConflict = await ReadOrderAsync(factory, order.OrderId);
            Assert.Equal(2m, afterConflict.CanceledQuantity);
            Assert.Equal(2, afterConflict.CancellationEvents);
            Assert.Equal(2, afterConflict.Operations.Count);
        }
        finally
        {
            foreach (var response in concurrentResponses) response.Dispose();
        }

        var missingProduct = Guid.NewGuid();
        var missingOrder = await CreateProcessingOrderAsync(factory, missingProduct, 3m);
        using var missingLocationRequest = CreateRequest(missingOrder.OrderId, missingOrder.LineId, 1m,
            [Guid.NewGuid().ToString("D")], reason);
        using var missingLocationResponse = await backOffice.SendAsync(missingLocationRequest);
        Assert.Equal(HttpStatusCode.Accepted, missingLocationResponse.StatusCode);
        var missingLocationBody = await JsonAsync(missingLocationResponse);
        Assert.True(missingLocationBody.GetProperty("cancellationApplied").GetBoolean());
        Assert.False(missingLocationBody.GetProperty("restockConfirmed").GetBoolean());
        Assert.Equal("restock_pending", missingLocationBody.GetProperty("code").GetString());
        var missingOperationId = missingLocationBody.GetProperty("operationId").GetGuid();
        Assert.Null(Assert.Single((await ReadOrderAsync(factory, missingOrder.OrderId)).Operations)
            .InventoryRestockConfirmedAt);
        Assert.Equal(0L, await CountInventoryReceiptsAsync(missingOperationId));
        Assert.Equal(0m, await SumInventoryRestockAsync(missingOperationId));

        var blockedProduct = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), blockedProduct);
        var blockedOrder = await CreateProcessingOrderAsync(factory, blockedProduct, 3m);
        var blockedKey = Guid.NewGuid();
        var blockedCancellation = await CancelDirectlyAsync(factory, blockedOrder.OrderId, blockedOrder.LineId,
            blockedKey, 1m, reason);
        var blockedOperationId = Assert.IsType<Guid>(blockedCancellation.OperationId);
        await RegisterConflictingInventoryReceiptAsync(factory, blockedOperationId, blockedProduct);
        using var blockedRequest = CreateRequest(blockedOrder.OrderId, blockedOrder.LineId, 1m,
            [blockedKey.ToString("D")], reason);
        using var blockedResponse = await backOffice.SendAsync(blockedRequest);
        Assert.Equal(HttpStatusCode.Conflict, blockedResponse.StatusCode);
        var blockedBody = await JsonAsync(blockedResponse);
        Assert.Equal("restock_blocked", blockedBody.GetProperty("code").GetString());
        Assert.True(blockedBody.GetProperty("cancellationApplied").GetBoolean());
        Assert.False(blockedBody.GetProperty("restockConfirmed").GetBoolean());
        var blockedState = await ReadOrderAsync(factory, blockedOrder.OrderId);
        Assert.Equal(1m, blockedState.CanceledQuantity);
        Assert.Equal(1, blockedState.CancellationEvents);
        Assert.Null(Assert.Single(blockedState.Operations).InventoryRestockConfirmedAt);

        var invalidOrder = await CreateProcessingOrderAsync(factory, Guid.NewGuid(), 3m);
        var callsBeforeInvalidRequests = factory.CancellationRestockCalls;
        foreach (var values in new string[]?[]
                 {
                     null,
                     [""],
                     ["not-a-uuid"],
                     [Guid.Empty.ToString("D")],
                     [Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D")]
                 })
        {
            using var invalidRequest = CreateRequest(invalidOrder.OrderId, invalidOrder.LineId, 1m, values, reason);
            using var invalidResponse = await backOffice.SendAsync(invalidRequest);
            Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
            Assert.Equal("invalid_idempotency_key", (await JsonAsync(invalidResponse)).GetProperty("code").GetString());
        }

        using var unauthorizedRequest = CreateRequest(invalidOrder.OrderId, invalidOrder.LineId, 1m,
            [Guid.NewGuid().ToString("D")], reason);
        using var unauthorizedResponse = await anonymous.SendAsync(unauthorizedRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorizedResponse.StatusCode);
        var afterInvalid = await ReadOrderAsync(factory, invalidOrder.OrderId);
        Assert.Equal(0m, afterInvalid.CanceledQuantity);
        Assert.Equal(0, afterInvalid.CancellationEvents);
        Assert.Empty(afterInvalid.Operations);
        Assert.Equal(callsBeforeInvalidRequests, factory.CancellationRestockCalls);
    }

    [LocalDbMigrationFact]
    public async Task Invalid_or_impersonated_operator_cannot_start_cancellation()
    {
        using var factory = CreateFactory(enabled: true);
        await AssertFreshLocalDatabaseAsync();
        using var warmup = factory.CreateClient();
        using var started = await warmup.GetAsync("/api/catalog/categories");
        Assert.True(started.IsSuccessStatusCode);

        var productId = Guid.NewGuid();
        var locationId = Guid.NewGuid();
        await SeedLocationAndProductAsync(locationId, productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var callsBefore = factory.CancellationRestockCalls;

        foreach (var nameIdentifier in new string?[] { "not-a-guid", Guid.Empty.ToString("D"), null })
        {
            using var invalidOperator = AuthenticatedClient(factory, nameIdentifier);
            using var invalidRequest = CreateRequest(order.OrderId, order.LineId, 1m,
                [Guid.NewGuid().ToString("D")]);
            using var invalidResponse = await invalidOperator.SendAsync(invalidRequest);
            Assert.Equal(HttpStatusCode.Unauthorized, invalidResponse.StatusCode);
        }

        using var admin = await LoginBackOfficeAsync(factory, warmup, "admin@onlineshop.local");
        using var targetOperator = await LoginBackOfficeAsync(factory, warmup);
        using var targetIdentity = await targetOperator.GetAsync("/api/auth/me");
        var targetOperatorId = Guid.Parse((await JsonAsync(targetIdentity)).GetProperty("id").GetString()!);
        using var impersonatedOperator = await StartImpersonationAsync(factory, admin, targetOperatorId);
        using var impersonatedRequest = CreateRequest(order.OrderId, order.LineId, 1m,
            [Guid.NewGuid().ToString("D")]);
        using var impersonatedResponse = await impersonatedOperator.SendAsync(impersonatedRequest);
        Assert.Equal(HttpStatusCode.Forbidden, impersonatedResponse.StatusCode);

        var unchanged = await ReadOrderAsync(factory, order.OrderId);
        Assert.Equal(0m, unchanged.CanceledQuantity);
        Assert.Equal(0, unchanged.CancellationEvents);
        Assert.Empty(unchanged.Operations);
        Assert.Equal(callsBefore, factory.CancellationRestockCalls);
    }

    [LocalDbMigrationFact]
    public async Task Legacy_operation_keeps_null_initiator_after_migration_and_replay()
    {
        using var factory = CreateFactory(enabled: true);
        await AssertFreshLocalDatabaseAsync();
        using var anonymous = factory.CreateClient();
        using var operatorA = await LoginBackOfficeAsync(factory, anonymous);
        using var operatorIdentity = await operatorA.GetAsync("/api/auth/me");
        var initiatingOperatorId = Guid.Parse((await JsonAsync(operatorIdentity)).GetProperty("id").GetString()!);

        var productId = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var key = Guid.NewGuid().ToString("D");
        const string reason = "Legacy operation migration probe";
        using var initialRequest = CreateRequest(order.OrderId, order.LineId, 1m, [key], reason);
        using var initialResponse = await operatorA.SendAsync(initialRequest);
        Assert.Equal(HttpStatusCode.OK, initialResponse.StatusCode);
        var initialOperationId = (await JsonAsync(initialResponse)).GetProperty("operationId").GetGuid();
        Assert.Equal(initiatingOperatorId,
            Assert.Single((await ReadOrderAsync(factory, order.OrderId)).Operations).InitiatedByUserId);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            await db.GetService<IMigrator>().MigrateAsync("20261204161038_ConfirmOrderCancellationRestock");
            await db.GetService<IMigrator>().MigrateAsync();
        }

        Assert.Null(Assert.Single((await ReadOrderAsync(factory, order.OrderId)).Operations).InitiatedByUserId);
        using var operatorB = await LoginBackOfficeAsync(factory, anonymous, "admin@onlineshop.local");
        using var replayRequest = CreateRequest(order.OrderId, order.LineId, 1m, [key], reason);
        using var replayResponse = await operatorB.SendAsync(replayRequest);
        Assert.Equal(HttpStatusCode.OK, replayResponse.StatusCode);
        Assert.Equal(initialOperationId, (await JsonAsync(replayResponse)).GetProperty("operationId").GetGuid());

        var replayedOrder = await ReadOrderAsync(factory, order.OrderId);
        Assert.Equal(1m, replayedOrder.CanceledQuantity);
        Assert.Equal(1, replayedOrder.CancellationEvents);
        Assert.Null(Assert.Single(replayedOrder.Operations).InitiatedByUserId);
    }

    [LocalDbMigrationFact]
    public async Task Cancellation_receipt_query_is_read_only_for_confirmed_and_unconfirmed_receipts()
    {
        using var factory = CreateFactory(enabled: true, receiptQueryEnabled: true);
        await AssertFreshLocalDatabaseAsync();
        using var anonymous = factory.CreateClient();
        using var operatorA = await LoginBackOfficeAsync(factory, anonymous);

        var confirmedProduct = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), confirmedProduct);
        var confirmedOrder = await CreateProcessingOrderAsync(factory, confirmedProduct, 3m);
        var confirmedKey = Guid.NewGuid().ToString("D");
        using (var post = CreateRequest(confirmedOrder.OrderId, confirmedOrder.LineId, 1m, [confirmedKey]))
        using (var response = await operatorA.SendAsync(post))
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var confirmedBefore = await ReadOrderAsync(factory, confirmedOrder.OrderId);
        Assert.NotNull(Assert.Single(confirmedBefore.Operations).InventoryRestockConfirmedAt);
        await AssertReceiptReadsArePassiveAsync(factory, operatorA, confirmedOrder.OrderId, confirmedKey,
            "confirmed");

        var pendingProduct = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), pendingProduct);
        var pendingOrder = await CreateProcessingOrderAsync(factory, pendingProduct, 3m);
        var pendingKey = Guid.NewGuid().ToString("D");
        factory.LoseNextCancellationRestockResponse();
        using (var post = CreateRequest(pendingOrder.OrderId, pendingOrder.LineId, 1m, [pendingKey]))
        using (var response = await operatorA.SendAsync(post))
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var pendingBefore = await ReadOrderAsync(factory, pendingOrder.OrderId);
        var pendingOperation = Assert.Single(pendingBefore.Operations);
        Assert.Null(pendingOperation.InventoryRestockConfirmedAt);
        Assert.Equal(1L, await CountInventoryReceiptsAsync(pendingOperation.OperationId));
        await AssertReceiptReadsArePassiveAsync(factory, operatorA, pendingOrder.OrderId, pendingKey,
            "unconfirmed");
    }

    [LocalDbMigrationFact]
    public async Task Cancellation_receipt_query_validates_identity_and_masks_every_nonmatching_receipt()
    {
        using var factory = CreateFactory(enabled: true, receiptQueryEnabled: true);
        await AssertFreshLocalDatabaseAsync();
        using var anonymous = factory.CreateClient();
        using var operatorA = await LoginBackOfficeAsync(factory, anonymous);
        using var operatorIdentity = await operatorA.GetAsync("/api/auth/me");
        var operatorAId = Guid.Parse((await JsonAsync(operatorIdentity)).GetProperty("id").GetString()!);
        using var admin = await LoginBackOfficeAsync(factory, anonymous, "admin@onlineshop.local");

        var productId = Guid.NewGuid();
        await SeedLocationAndProductAsync(Guid.NewGuid(), productId);
        var order = await CreateProcessingOrderAsync(factory, productId, 3m);
        var key = Guid.NewGuid().ToString("D");
        using (var post = CreateRequest(order.OrderId, order.LineId, 1m, [key]))
        using (var response = await operatorA.SendAsync(post))
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        foreach (var invalidHeader in new string[]?[]
                 {
                     null,
                     [""],
                     ["not-a-guid"],
                     [Guid.Empty.ToString("D")],
                     [Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D")]
                 })
        {
            using var invalidRequest = CreateReceiptRequest(order.OrderId, invalidHeader);
            using var invalidResponse = await operatorA.SendAsync(invalidRequest);
            Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
            AssertNoStore(invalidResponse);
        }

        using (var invalidIdentity = AuthenticatedClient(factory, "not-a-guid"))
        using (var request = CreateReceiptRequest(order.OrderId, [key]))
        using (var response = await invalidIdentity.SendAsync(request))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            AssertNoStore(response);
        }

        using (var missingIdentity = AuthenticatedClient(factory, null))
        using (var request = CreateReceiptRequest(order.OrderId, [key]))
        using (var response = await missingIdentity.SendAsync(request))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            AssertNoStore(response);
        }

        using (var emptyIdentity = AuthenticatedClient(factory, Guid.Empty.ToString("D")))
        using (var request = CreateReceiptRequest(order.OrderId, [key]))
        using (var response = await emptyIdentity.SendAsync(request))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            AssertNoStore(response);
        }

        using (var impersonated = await StartImpersonationAsync(factory, admin, operatorAId))
        using (var request = CreateReceiptRequest(order.OrderId, [key]))
        using (var response = await impersonated.SendAsync(request))
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            AssertNoStore(response);
        }

        using (var request = CreateReceiptRequest(order.OrderId, [key]))
        using (var response = await anonymous.SendAsync(request))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            AssertNoStore(response);
        }

        await AssertReceiptNotFoundAsync(operatorA, order.OrderId, [Guid.NewGuid().ToString("D")]);
        await AssertReceiptNotFoundAsync(operatorA, Guid.NewGuid(), [key]);

        using (var otherOperator = await LoginBackOfficeAsync(factory, anonymous, "admin@onlineshop.local"))
            await AssertReceiptNotFoundAsync(otherOperator, order.OrderId, [key]);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            await db.GetService<IMigrator>().MigrateAsync("20261204161038_ConfirmOrderCancellationRestock");
            await db.GetService<IMigrator>().MigrateAsync();
        }

        await AssertReceiptNotFoundAsync(operatorA, order.OrderId, [key]);
    }

    private EnabledCancellationApiFactory CreateFactory(bool enabled, bool receiptQueryEnabled = false)
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));
        _database = $"OnlineShopTests_{Guid.NewGuid():N}";
        var factory = new EnabledCancellationApiFactory(_database, enabled, receiptQueryEnabled);
        _connectionString = factory.InstanceConnectionString;
        return factory;
    }

    private async Task AssertFreshLocalDatabaseAsync()
    {
        Assert.Matches("^OnlineShopTests_[0-9a-f]{32}$", _database);
        var masterConnection = new SqlConnectionStringBuilder(_connectionString) { InitialCatalog = "master" };
        Assert.Contains("(localdb)\\MSSQLLocalDB", masterConnection.DataSource, StringComparison.OrdinalIgnoreCase);
        await using var connection = new SqlConnection(masterConnection.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@database)", connection);
        command.Parameters.AddWithValue("@database", _database);
        var databaseId = await command.ExecuteScalarAsync();
        Assert.True(databaseId is null or DBNull,
            $"Refusing to migrate non-fresh LocalDB database '{_database}'.");
    }

    private static async Task<HttpClient> LoginBackOfficeAsync(TestApiFactory factory, HttpClient anonymous,
        string email = "backoffice@onlineshop.local")
    {
        using var warmup = await anonymous.GetAsync("/api/catalog/categories");
        Assert.True(warmup.IsSuccessStatusCode,
            $"Test API did not start: {(int)warmup.StatusCode} {await warmup.Content.ReadAsStringAsync()}");
        using var login = await anonymous.PostAsJsonAsync("/api/auth/login/backoffice",
            new { email, password = "Aa@123456" });
        Assert.True(login.IsSuccessStatusCode,
            $"BackOffice login failed: {(int)login.StatusCode} {await login.Content.ReadAsStringAsync()}");
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<HttpClient> StartImpersonationAsync(TestApiFactory factory, HttpClient admin,
        Guid targetUserId)
    {
        using var response = await admin.PostAsJsonAsync($"/api/admin/impersonate/{targetUserId:D}", new { });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = (await JsonAsync(response)).GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static HttpClient AuthenticatedClient(TestApiFactory factory, string? nameIdentifier)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, "BackOffice") };
        if (nameIdentifier is not null)
            claims.Add(new Claim(ClaimTypes.NameIdentifier, nameIdentifier));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestApiFactory.SigningKey));
        var token = new JwtSecurityToken("OnlineShop.Api", "OnlineShop.Api", claims,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            new JwtSecurityTokenHandler().WriteToken(token));
        return client;
    }

    private static HttpRequestMessage CreateRequest(Guid orderId, Guid orderLineId, decimal quantity,
        string[]? keyValues, string reason = "HTTP partial cancellation")
    {
        var request = new HttpRequestMessage(HttpMethod.Post,
            $"/api/v2/orders/{orderId:D}/cancel-lines")
        {
            Content = JsonContent.Create(new
            {
                lines = new[] { new { orderLineId, quantity } },
                reason
            })
        };
        if (keyValues is { Length: > 0 })
            request.Headers.TryAddWithoutValidation("Idempotency-Key", keyValues);
        return request;
    }

    private static HttpRequestMessage CreateReceiptRequest(Guid orderId, string[]? keyValues)
    {
        var request = new HttpRequestMessage(HttpMethod.Get,
            $"/api/v2/orders/{orderId:D}/cancellation-receipt");
        if (keyValues is not null)
            request.Headers.TryAddWithoutValidation("Idempotency-Key", keyValues);
        return request;
    }

    private async Task AssertReceiptReadsArePassiveAsync(EnabledCancellationApiFactory factory,
        HttpClient operatorClient, Guid orderId, string requestKey, string expectedRestockConfirmation)
    {
        var before = await ReadOrderAsync(factory, orderId);
        var operationBefore = Assert.Single(before.Operations);
        var inventoryReceiptsBefore = await CountInventoryReceiptsAsync(operationBefore.OperationId);
        var inventoryQuantityBefore = await SumInventoryRestockAsync(operationBefore.OperationId);
        var inventoryCallsBefore = factory.CancellationRestockCalls;
        Guid? firstReadOperationId = null;

        for (var readIndex = 0; readIndex < 2; readIndex++)
        {
            using var request = CreateReceiptRequest(orderId, [requestKey]);
            using var response = await operatorClient.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            AssertNoStore(response);
            var receipt = await JsonAsync(response);
            var returnedOperationId = receipt.GetProperty("operationId").GetGuid();
            Assert.Equal(operationBefore.OperationId, returnedOperationId);
            Assert.True(receipt.GetProperty("cancellationApplied").GetBoolean());
            Assert.Equal(expectedRestockConfirmation,
                receipt.GetProperty("restockConfirmation").GetString());
            Assert.False(receipt.TryGetProperty("reason", out _));
            Assert.False(receipt.TryGetProperty("fingerprint", out _));
            Assert.False(receipt.TryGetProperty("requestKey", out _));
            Assert.False(receipt.TryGetProperty("initiatedByUserId", out _));
            Assert.False(receipt.TryGetProperty("retryInstruction", out _));
            if (firstReadOperationId is { } firstId)
                Assert.Equal(firstId, returnedOperationId);
            else
                firstReadOperationId = returnedOperationId;
        }

        var after = await ReadOrderAsync(factory, orderId);
        var operationAfter = Assert.Single(after.Operations);
        Assert.Equal(before.CanceledQuantity, after.CanceledQuantity);
        Assert.Equal(before.CancellationEvents, after.CancellationEvents);
        Assert.Equal(operationBefore.OperationId, operationAfter.OperationId);
        Assert.Equal(operationBefore.InitiatedByUserId, operationAfter.InitiatedByUserId);
        Assert.Equal(operationBefore.InventoryRestockConfirmedAt, operationAfter.InventoryRestockConfirmedAt);
        Assert.Equal(operationBefore.RestockLines, operationAfter.RestockLines);
        Assert.Equal(inventoryReceiptsBefore, await CountInventoryReceiptsAsync(operationAfter.OperationId));
        Assert.Equal(inventoryQuantityBefore, await SumInventoryRestockAsync(operationAfter.OperationId));
        Assert.Equal(inventoryCallsBefore, factory.CancellationRestockCalls);
    }

    private static async Task AssertReceiptNotFoundAsync(HttpClient client, Guid orderId, string[]? keyValues)
    {
        using var request = CreateReceiptRequest(orderId, keyValues);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertNoStore(response);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
    }

    private static void AssertNoStore(HttpResponseMessage response) =>
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<SeededOrder> CreateProcessingOrderAsync(TestApiFactory factory, Guid productId,
        decimal quantity)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var order = Order.Create("Idempotent HTTP cancellation test order");
        order.AddLine(CatalogProductId.From(productId), $"Product {productId:N}", 300m, quantity);
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
        order.MarkPaid("test-payment");
        order.ChangeStatus(OrderStatus.Processing, "test-operator");
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return new SeededOrder(order.Id.Value, order.Lines.Single().Id.Value);
    }

    private static async Task<CancelOrderLinesCommandResult> CancelDirectlyAsync(TestApiFactory factory, Guid orderId,
        Guid lineId, Guid key, decimal quantity, string reason)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<OrdersDbContext>>();
        return await new CancelOrderLinesCommandHandler(options).HandleAsync(new CancelOrderLinesCommand(orderId,
            key, [new CancelOrderLineCommand(lineId, quantity)], reason, "test-operator",
            Guid.Parse("44444444-4444-4444-8444-444444444444")));
    }

    private static async Task RegisterConflictingInventoryReceiptAsync(TestApiFactory factory, Guid operationId,
        Guid productId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var restock = scope.ServiceProvider.GetRequiredService<ICancellationRestockService>();
        var result = await restock.RegisterAsync(operationId, [new RestockLine(productId, 2m)],
            "order-partial-cancel");
        Assert.Equal(CancellationRestockStatus.Registered, result.Status);
    }

    private static async Task<OrderSnapshot> ReadOrderAsync(TestApiFactory factory, Guid orderId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var typedOrderId = OrderId.From(orderId);
        var order = await db.Orders.AsNoTracking().Include(item => item.Lines).Include(item => item.Timeline)
            .SingleAsync(item => item.Id == typedOrderId);
        var operations = await db.Set<OrderCancellationOperation>().AsNoTracking()
            .Include(item => item.RestockLines)
            .Where(item => item.OrderId == typedOrderId)
            .ToListAsync();
        return new OrderSnapshot(order.Lines.Sum(line => line.CanceledQuantity),
            order.Timeline.Count(entry => entry.Kind == OrderTimelineKind.LineCanceled),
            operations.Select(item => new OperationSnapshot(item.OperationId, item.InitiatedByUserId,
                item.InventoryRestockConfirmedAt,
                item.RestockLines.Select(line => line.Quantity).ToArray())).ToArray());
    }

    private Task SeedLocationAndProductAsync(Guid locationId, Guid productId) => ExecuteSqlAsync(
        "INSERT INTO [Inventory].[StockLocations] ([Id], [Name], [Kind], [Address], [IsActive]) VALUES (@location, N'Idempotent HTTP cancellation test location', 3, NULL, 1); " +
        "INSERT INTO [Inventory].[StockLedgerEntries] ([Id], [ProductId], [LocationId], [Quantity], [IsInbound], [Kind], [OccurredAt], [Reference]) VALUES (@entry, @product, @location, 10, 1, 5, SYSDATETIMEOFFSET(), N'Idempotent HTTP cancellation test seed')",
        ("@location", locationId), ("@entry", Guid.NewGuid()), ("@product", productId));

    private Task<long> CountInventoryReceiptsAsync(Guid operationId) => ScalarAsync<long>(
        "SELECT COUNT(*) FROM [Inventory].[CancellationRestockReceipts] WHERE [OperationId] = @operation",
        ("@operation", operationId));

    private Task<decimal> SumInventoryRestockAsync(Guid operationId) => ScalarAsync<decimal>(
        "SELECT COALESCE(SUM([Quantity]), 0) FROM [Inventory].[StockLedgerEntries] WHERE [Reference] = @reference AND [Kind] = 6",
        ("@reference", $"Cancellation {operationId:N}"));

    private Task<decimal> SumInventoryRestockForProductAsync(Guid productId) => ScalarAsync<decimal>(
        "SELECT COALESCE(SUM([Quantity]), 0) FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product AND [Kind] = 6 AND [Reference] LIKE N'Cancellation %'",
        ("@product", productId));

    private async Task ExecuteSqlAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<T> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        var scalarResult = await command.ExecuteScalarAsync();
        return (T)Convert.ChangeType(scalarResult!, typeof(T));
    }

    private sealed class EnabledCancellationApiFactory(string databaseName, bool enableCancellationRetry,
        bool enableReceiptQuery)
        : TestApiFactory(databaseName)
    {
        private int _loseNextRestockResponse;
        private int _cancellationRestockCalls;

        internal int CancellationRestockCalls => Volatile.Read(ref _cancellationRestockCalls);
        internal void LoseNextCancellationRestockResponse() => Volatile.Write(ref _loseNextRestockResponse, 1);
        internal bool ShouldLoseNextCancellationRestockResponse() =>
            Interlocked.Exchange(ref _loseNextRestockResponse, 0) == 1;
        internal void RecordCancellationRestockCall() => Interlocked.Increment(ref _cancellationRestockCalls);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            var ordersSettings = new Dictionary<string, string?>();
            if (enableCancellationRetry)
                ordersSettings["Orders:EnableIdempotentPartialCancellationEndpoint"] = "true";
            if (enableReceiptQuery)
                ordersSettings["Orders:EnableCancellationReceiptQueryEndpoint"] = "true";
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(ordersSettings));

            builder.ConfigureTestServices(services =>
            {
                var existing = services.Last(descriptor =>
                    descriptor.ServiceType == typeof(ICancellationRestockService));
                services.RemoveAll<ICancellationRestockService>();
                services.AddScoped<ICancellationRestockService>(provider => new RecordingRestockResponseService(
                    (ICancellationRestockService)(existing.ImplementationFactory?.Invoke(provider)
                        ?? (existing.ImplementationType is { } implementationType
                            ? ActivatorUtilities.CreateInstance(provider, implementationType)
                            : existing.ImplementationInstance!)), this));
            });
        }
    }

    private sealed class RecordingRestockResponseService(ICancellationRestockService inner,
        EnabledCancellationApiFactory owner) : ICancellationRestockService
    {
        public async Task<CancellationRestockResult> RegisterAsync(Guid operationId,
            IReadOnlyCollection<RestockLine> lines, string reason, CancellationToken cancellationToken = default)
        {
            owner.RecordCancellationRestockCall();
            var result = await inner.RegisterAsync(operationId, lines, reason, cancellationToken);
            if (owner.ShouldLoseNextCancellationRestockResponse())
                throw new IOException("Simulated lost Inventory acknowledgement after commit.");
            return result;
        }
    }

    private sealed record SeededOrder(Guid OrderId, Guid LineId);
    private sealed record OperationSnapshot(Guid OperationId, Guid? InitiatedByUserId,
        DateTimeOffset? InventoryRestockConfirmedAt, IReadOnlyList<decimal> RestockLines);
    private sealed record OrderSnapshot(decimal CanceledQuantity, int CancellationEvents,
        IReadOnlyList<OperationSnapshot> Operations);
}
