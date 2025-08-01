using Templete.Domain;
using Templete.Domain.Entities;

namespace Templete.Application.Dtos;

public class OrderDto : IEntityDto
{
    public int? Id { get; set; }
    public string CustomerName { get; set; }
    public string CustomerPhone { get; set; }
    public OrderStatus Status { get; set; }
    public decimal TotalPrice => Items.Sum(item => item.Price * item.Quantity);
    public ICollection<OrderItemDto> Items { get; set; }
}

