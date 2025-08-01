
namespace Wasalha.Api.Helpers
{
    public class MappingConfigurations : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            #region User
            config.NewConfig<User, UserResponse>()
                .Map(dest => dest.Username, src => src.UserName)
                .TwoWays();

            config.NewConfig<User, MerchantDto>()
                .Map(dest => dest.Username, src => src.UserName)
                .Map(dest => dest.FreeDeliveryRetries, src => src.FreeDeliveryRetries)
                .TwoWays();

            config.NewConfig<User, DeliveryDto>()
                .Map(dest => dest.Username, src => src.UserName)
                .Map(dest => dest.Phone2, src => src.Phone2)
                .Map(dest => dest.Latitude, src => src.Latitude)
                .Map(dest => dest.Longitude, src => src.Longitude)
                .Map(dest => dest.DeliveryEarningMethod, src => src.DeliveryEarningMethod)
                .Map(dest => dest.DeliveryEarningPerOrder, src => src.DeliveryEarningPerOrder)
                .TwoWays();

            config.NewConfig<User, EmployeeDto>()
                .Map(dest => dest.Username, src => src.UserName)
                .Map(dest => dest.MerchantId, src => src.MerchantId)
                .Map(dest => dest.MerchantName, src => src.Merchant.UserName)
                .Map(dest => dest.BusinessAssignments, src => src.BusinessAssignments)
                .TwoWays();
            #endregion

            #region Address
            config.NewConfig<Governorate, GovernorateDto>()
                .TwoWays();
            config.NewConfig<Governorate, GovernorateRequestDto>()
                .TwoWays();
            #endregion

            #region Business
            config.NewConfig<Business, BusinessDto>()
                .Map(dest => dest.BusinessFieldName, src => src.BusinessField.Name)
                .Map(dest => dest.MerchantName, src => src.Merchant.UserName)
                .Map(dest => dest.GovernorateName, src => src.Governorate.Name)
                .Map(dest => dest.CityName, src => src.City.Name)
                .Map(dest => dest.AreaName, src => src.Area.Name)
                .Map(dest => dest.BusinessAssignments, src => src.BusinessAssignments)
                .TwoWays();
            #endregion

            #region BusinessAssignment
            config.NewConfig<BusinessAssignment, UserResponse>()
                .Map(dest => dest.Id, src => src.UserId)
                .Map(dest => dest.Username, src => src.User.UserName)
                .Map(dest => dest.Name, src => src.User.Name)
                .Map(dest => dest.Email, src => src.User.Email)
                .Map(dest => dest.PhoneNumber, src => src.User.PhoneNumber)
                .Map(dest => dest.DeviceToken, src => src.User.DeviceToken)
                .TwoWays();
            #endregion

            #region Order
            config.NewConfig<Order, OrderDto>()
                .Map(dest => dest.BusinessName, src => src.Business.Name)
                .Map(dest => dest.DeliveryName, src => src.Delivery.Name)
                .Map(dest => dest.AreaName, src => src.Area.Name)
                .Map(dest => dest.AreaPrice, src => src.Area.DeliveryPrice)
                .Map(dest => dest.CustomerName, src => src.CustomerName)
                .Map(dest => dest.CustomerPhone, src => src.CustomerPhone)
                .TwoWays();

            TypeAdapterConfig<OrderRequestDto, Order>
                .NewConfig()
                .Ignore(dest => dest.Area);

            config.NewConfig<OrderItem, OrderItemDto>()
                .TwoWays();
            #endregion

            #region DeliveryAttempt
            config.NewConfig<DeliveryAttempt, DeliveryAttemptDto>()
                .Map(dest => dest.Payer, src => src.Payer)
                .TwoWays();
            config.NewConfig<DeliveryAttemptRequestDto, DeliveryAttempt>()
                .Map(dest => dest.Payer, src => src.Payer)
                .TwoWays();
            #endregion
        }
    }
}
