

namespace Wasalha.Api.Controllers
{
    public class BusinessController : BaseApiController<Business, BusinessDto, BusinessRequestDto>
    {
        private readonly IBaseRepository<User> _userRepository;
        public BusinessController(IServiceProvider _serviceProvider, IStringLocalizer<Business> localization, IBaseRepository<User> userRepository) : base(_serviceProvider, localization)
        {
            _userRepository = userRepository;
        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllBusinessesByMerchantId([FromBody] BaseSpecPrams<BusinessDto> specParams, int? merchantId)
        {
            var userId = User.GetUserId();

            if (User.IsInRole(AppRoles.Merchant))
                merchantId = userId;

            var query = _baseRepository.AsQueryable(x => x.MerchantId == merchantId)
                                        .Include(b => b.BusinessAssignments)
                                            .ThenInclude(ba => ba.User)
                                        .ProjectToType<BusinessDto>()
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await query.CountAsync();
            var data = new List<BusinessDto>();

            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                    .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                    .Take(specParams.pageSize)
                    .ToListAsync();

            var pagedResult = new Pagination<BusinessDto>(
                specParams.pageIndex,
                specParams.pageSize,
                data.Count,
                data,
                totalItems
            );

            return Ok(pagedResult);
        }

        public override async Task<IActionResult> Add([FromBody] BusinessRequestDto addDto)
        {
            var user = await _userRepository.AsQueryable()
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == addDto.MerchantId);

            if (user == null)
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"UserId: {addDto.MerchantId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            if (!user.UserRoles.Any(ur => ur.Role.Name == AppRoles.Merchant))
            {
                var message = string.Format(_localization[JsonKey.NotMerchant], $"UserId: {addDto.MerchantId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }


            return await base.Add(addDto);
        }
    }
}
