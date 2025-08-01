using Templete.Domain.Entities;

namespace Templete.Application.Parameters;

public class OrderRequestDto
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;

    public ICollection<OrderItemRequestDto> Items { get; set; }

}
