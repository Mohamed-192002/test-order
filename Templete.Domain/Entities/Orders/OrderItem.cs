namespace Templete.Domain.Entities;

public class OrderItem : EntityBase
{
    public int OrderId { get; set; }
    public Order Order { get; set; }
    public int Quantity { get; set; }
    public string ProductName { get; set; }
    public decimal Price { get; set; }
}

