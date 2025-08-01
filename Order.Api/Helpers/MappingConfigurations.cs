namespace OrderTest.Api.Helpers
{
    public class MappingConfigurations : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
          
            #region Order
            config.NewConfig<Order, OrderDto>()
                .TwoWays();


            config.NewConfig<OrderItem, OrderItemDto>()
                .TwoWays();
            #endregion

            
        }
    }
}
