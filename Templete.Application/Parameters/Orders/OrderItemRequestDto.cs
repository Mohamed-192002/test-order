namespace Templete.Application.Parameters;

public class OrderItemRequestDto
{
    public int Quantity { get; set; }
    public string ProductName { get; set; }
    public decimal Price { get; set; }
}
