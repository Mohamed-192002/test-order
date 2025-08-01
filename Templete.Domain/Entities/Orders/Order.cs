
namespace Templete.Domain.Entities;

public class Order : EntityBase
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;

    public OrderStatus Status { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    public decimal TotalPrice => Items.Sum(item => item.Price * item.Quantity);
}

