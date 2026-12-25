using Microsoft.AspNetCore.Mvc;
using Shop.Application;

namespace Shop.Api;

/// <summary>Той самий маршрут у стилі контролерів. У проєкті не під'єднаний, лише для порівняння.</summary>
[ApiController]
[Route("orders")]
public sealed class OrdersController(GetOrderHandler getOrder) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderView>> GetAsync(Guid id, CancellationToken ct) =>
        await getOrder.HandleAsync(new GetOrder(id), ct) is { } view ? Ok(view) : NotFound();
}
