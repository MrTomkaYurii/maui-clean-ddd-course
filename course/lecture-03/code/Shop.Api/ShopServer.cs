using Shop.Application;
using Shop.Domain;
using Shop.Infrastructure;

namespace Shop.Api;

public sealed record PlaceOrderBody(string Customer, string CardToken, OrderLine[] Lines);

public static class ShopServer
{
    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Корінь композиції сервера.
        builder.Services.AddSingleton<InMemoryOrders>();
        builder.Services.AddSingleton<IOrders>(sp => sp.GetRequiredService<InMemoryOrders>());
        builder.Services.AddSingleton<IUnitOfWork>(sp => sp.GetRequiredService<InMemoryOrders>());
        builder.Services.AddSingleton<IPayments, SandboxPayments>();
        builder.Services.AddScoped<PlaceOrderHandler>();
        builder.Services.AddScoped<GetOrderHandler>();
        builder.Services.AddProblemDetails();
        builder.Services.AddOpenApi();

        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.MapOpenApi();
        app.MapOrders();
        return app;
    }

    public static void MapOrders(this IEndpointRouteBuilder routes)
    {
        var orders = routes.MapGroup("/orders");

        orders.MapPost("", async (PlaceOrderBody body, PlaceOrderHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(
                new PlaceOrder(body.Customer, body.CardToken, body.Lines), ct);
            return result.IsOk
                ? Results.Created($"/orders/{result.Value}", new { id = result.Value })
                : Results.Problem(result.Refusal!.Message, statusCode: 422, title: result.Refusal.Code);
        });

        orders.MapGet("/{id:guid}", async (Guid id, GetOrderHandler handler, CancellationToken ct) =>
            await handler.HandleAsync(new GetOrder(id), ct) is { } view
                ? Results.Ok(view) : Results.NotFound());
    }
}
