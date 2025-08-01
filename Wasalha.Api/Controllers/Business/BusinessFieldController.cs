
namespace Wasalha.Api.Controllers
{
    public class BusinessFieldController : BaseApiController<BusinessField, BusinessFieldDto, BusinessFieldRequestDto>
    {
        public BusinessFieldController(IServiceProvider _serviceProvider, IStringLocalizer<BusinessField> localization) : base(_serviceProvider, localization)
        {
        }
    }
}
