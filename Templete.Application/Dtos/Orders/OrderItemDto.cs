namespace Templete.Application.Dtos
{
    public class OrderItemDto : IEntityDto
    {
        public int? Id { get; set; }
        public int OrderId { get; set; }
        public string ProductName { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }

    }
}
