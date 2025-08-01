
namespace Wasalha.Api.Controllers.Address
{
    public class GovernoratesController : BaseApiController<Governorate, GovernorateDto, GovernorateRequestDto>
    {
        public GovernoratesController(IServiceProvider serviceProvider, IStringLocalizer<Governorate> localization) : base(serviceProvider, localization)
        {
        }
    }
}
