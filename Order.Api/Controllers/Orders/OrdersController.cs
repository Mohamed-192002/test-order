using Microsoft.AspNetCore.Authorization;
using OrderTest.Api.Controllers.Common;
namespace OrderTest.Api.Controllers.Orders;

[AllowAnonymous]
public class OrdersController : BaseApiController<Order, OrderDto, OrderRequestDto>
{
    protected IBaseRepository<OrderItem> _itemRepository;

    public OrdersController(IServiceProvider _serviceProvider, IStringLocalizer<Order> localization, IBaseRepository<OrderItem> itemRepository) : base(_serviceProvider, localization)
    {
        _itemRepository = itemRepository;
    }
}