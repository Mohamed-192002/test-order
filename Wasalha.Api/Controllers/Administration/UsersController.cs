using Microsoft.AspNetCore.Authorization;
using System.Linq.Expressions;

namespace Wasalha.Api.Controllers
{
    [ApiController]
    [Authorize]
    public class UsersController : ControllerBase
    {
        #region Property
        private readonly IBaseRepository<User> _userRepository;
        private readonly IAuthService _authService;
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<Role> _roleManager;
        private readonly IUserQueryService _userQueryService;
        private readonly IStringLocalizer _localization;
        private readonly IBaseRepository<BusinessField> _businessFieldRepository;
        private readonly IBaseRepository<Business> _businessRepository;
        private readonly IBaseRepository<Area> _areaRepository;
        private readonly IBaseRepository<Wallet> _walletRepository;
        private readonly IUnitOfWork _unitOfWork;
        private IMapper _mapper;
        public UsersController(IStringLocalizer<UsersController> localization,
            IUnitOfWork _unitOfWork,
            IMapper mapper,
            IAuthService authService,
            UserManager<User> userManager,
            RoleManager<Role> roleManager,
            IImageServices imageService,
            IBaseRepository<User> userRepository,
            IUnitOfWork unitOfWork,
            IBaseRepository<BusinessField> businessFieldRepository,
            IBaseRepository<Area> areaRepository,
            IBaseRepository<Wallet> walletRepository,
            IBaseRepository<Business> businessRepository,
            IUserQueryService userQueryService)
        {
            _authService = authService;
            _userManager = userManager;
            _roleManager = roleManager;
            _userRepository = userRepository;
            _localization = localization;
            _mapper = mapper;
            this._unitOfWork = unitOfWork;
            _businessFieldRepository = businessFieldRepository;
            _areaRepository = areaRepository;
            _walletRepository = walletRepository;
            _businessRepository = businessRepository;
            _userQueryService = userQueryService;
        }
        #endregion

        #region Create User

        #region Create Admin or Accountant
        [HttpPost]
        [Route("/api/Users/CreateAdminOrAccountant/", Name = "CreateAdminOrAccountant")]
        [ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> CreateAdminOrAccountant(string roleName, [FromForm] UserRequest model)
        {
            var message = string.Empty;
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var allowedRoles = new[] { AppRoles.Admin, AppRoles.Accountant };
            if (!allowedRoles.Contains(roleName, StringComparer.OrdinalIgnoreCase))
                return BadRequest("Role is not allowed.");

            var result = await _authService.RegisterAsync(model);

            if (!result.IsAuthenticated)
                return StatusCode(500, new ApiResponse<string>(result.Message!, false));

            var user = await _userManager.FindByIdAsync(result.Id.ToString());
            if (user == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"UserId: {result.Id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            await _userManager.AddToRoleAsync(user, roleName);

            message = string.Format(_localization[JsonKey.AddSucess], model.Username);
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #region Create Merchant
        [HttpPost]
        [Route("/api/Users/CreateMerchant/", Name = "CreateMerchant")]
        [ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> CreateMerchant([FromForm] UserMerchantRequest model)
        {
            var message = string.Empty;
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _authService.RegisterAsync(model);

            if (!result.IsAuthenticated)
                return StatusCode(500, new ApiResponse<string>(result.Message!, false));

            var user = await _userManager.FindByIdAsync(result.Id.ToString());
            if (user == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"UserId: {result.Id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            await _userManager.AddToRoleAsync(user, AppRoles.Merchant);

            var wallet = new Wallet
            {
                UserId = user.Id,
                Balance = 0,
            };
            await _walletRepository.AddAsync(wallet);

            var businessFieldIds = model.BusinessFieldIds ?? [];
            var businessFields = _businessFieldRepository.GetAllAsync(b => businessFieldIds.Contains(b.Id));
            foreach (var field in businessFields)
            {
                user.UserBusinessFields.Add(new UserBusinessField
                {
                    BusinessFieldId = field.Id,
                    UserId = user.Id
                });
            }
            await _unitOfWork.Complete();

            message = string.Format(_localization[JsonKey.AddSucess], model.Username);
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #region Create Employee
        [HttpPost]
        [Route("/api/Users/CreateEmployee/", Name = "CreateEmployee")]
        [ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> CreateEmployee([FromForm] UserEmployeeRequest model)
        {
            var message = string.Empty;
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (User.IsInRole(AppRoles.Merchant))
                model.MerchantId = User.GetUserId()!.Value;
            else if (User.IsInRole(AppRoles.Admin))
            {
                if (model.MerchantId <= 0)
                {
                    message = string.Format(_localization[JsonKey.InvalidData], "MerchantId");
                    return BadRequest(new ApiResponse<string>(message, false));
                }
            }
            else
            {
                message = _localization[JsonKey.NotAuthorized];
                return StatusCode(403, new ApiResponse<string>(message, false));
            }

            var (merchant, errorResult) = await ValidateMerchantAsync(model.MerchantId);
            if (errorResult != null)
                return errorResult;

            var result = await _authService.RegisterAsync(model);

            if (!result.IsAuthenticated)
                return StatusCode(500, new ApiResponse<string>(result.Message!, false));

            var user = await _userManager.FindByIdAsync(result.Id.ToString());
            if (user == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"UserId: {result.Id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            await _userManager.AddToRoleAsync(user, AppRoles.Employee);

            await AssignBusinessesToEmployeeAsync(user, model.MerchantId, model.BusinessIds);
            await _unitOfWork.Complete();

            message = string.Format(_localization[JsonKey.AddSucess], model.Username);
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #region Create Delivery
        [HttpPost]
        [Route("/api/Users/CreateDelivery/", Name = "CreateDelivery")]
        [ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> CreateDelivery([FromForm] UserDeliveryRequest model)
        {
            var message = string.Empty;
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _authService.RegisterAsync(model);

            if (!result.IsAuthenticated)
                return StatusCode(500, new ApiResponse<string>(result.Message!, false));

            var user = await _userManager.FindByIdAsync(result.Id.ToString());
            if (user == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"UserId: {result.Id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            await _userManager.AddToRoleAsync(user, AppRoles.Delivery);

            if (model.DeliveryEarningMethod == DeliveryEarningMethod.Wallet)
            {
                var wallet = new Wallet
                {
                    UserId = user.Id,
                    Balance = 0,
                };
                await _walletRepository.AddAsync(wallet);
            }

            var areaIds = model.AreaIds ?? [];
            var areas = _areaRepository.GetAllAsync(a => areaIds.Contains(a.Id));
            foreach (var area in areas)
            {
                user.DeliveryAreaAssignments.Add(new DeliveryAreaAssignment
                {
                    DeliveryId = user.Id,
                    AreaId = area.Id,
                });
            }

            await _unitOfWork.Complete();

            message = string.Format(_localization[JsonKey.AddSucess], model.Username);
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #endregion

        #region Edit User

        #region Edit User
        [HttpPut]
        [Route("/api/Users/EditUser/", Name = "EditUser")]
        [ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> EditUserAsync([FromForm] EditUserRequest model)
        {
            string message = string.Empty;

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _authService.EditUser(model);

            if (!result.IsAuthenticated)
            {
                return StatusCode(500, new ApiResponse<string>(result.Message!, false));
            }

            SetRefreshTokenInCookie(result.RefreshToken!, result.RefreshTokenExpiration);

            message = string.Format(_localization[JsonKey.UpdateSucess], model.Username);
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #region Edit Merchant
        [HttpPut]
        [Route("/api/Users/EditMerchant/", Name = "EditMerchant")]
        [ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> EditMerchant([FromForm] EditMerchantRequest model)
        {
            string message = string.Empty;

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _authService.EditUser(model);

            if (!result.IsAuthenticated)
                return StatusCode(500, new ApiResponse<string>(result.Message!, false));

            SetRefreshTokenInCookie(result.RefreshToken!, result.RefreshTokenExpiration);

            var user = await _userManager.FindByIdAsync(result.Id.ToString());
            if (user != null)
            {
                user.UserBusinessFields.Clear();
                var businessFieldIds = model.BusinessFieldIds ?? [];
                var businessFields = _businessFieldRepository.GetAllAsync(b => businessFieldIds.Contains(b.Id));
                foreach (var field in businessFields)
                {
                    user.UserBusinessFields.Add(new UserBusinessField
                    {
                        BusinessFieldId = field.Id,
                        UserId = user.Id
                    });
                }
            }
            await _unitOfWork.Complete();

            message = string.Format(_localization[JsonKey.UpdateSucess], model.Username);
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #region Edit Delivery
        [HttpPut]
        [Route("/api/Users/EditDelivery/", Name = "EditDelivery")]
        [ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> EditDelivery([FromForm] EditDeliveryRequest model)
        {
            string message = string.Empty;
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            var result = await _authService.EditUser(model);
            if (!result.IsAuthenticated)
                return StatusCode(500, new ApiResponse<string>(result.Message!, false));
            SetRefreshTokenInCookie(result.RefreshToken!, result.RefreshTokenExpiration);
            var user = await _userManager.FindByIdAsync(result.Id.ToString());
            if (user == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"UserId: {result.Id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            if (model.DeliveryEarningMethod == DeliveryEarningMethod.Wallet && user.DeliveryEarningMethod != DeliveryEarningMethod.Wallet)
            {
                var wallet = await _walletRepository.GetAsync(w => w.UserId == user.Id);
                if (wallet == null)
                {
                    wallet = new Wallet
                    {
                        UserId = user.Id,
                        Balance = 0,
                    };
                    await _walletRepository.AddAsync(wallet);
                }
            }

            user.DeliveryAreaAssignments.Clear();
            var areaIds = model.AreaIds ?? [];
            var areas = _areaRepository.GetAllAsync(a => areaIds.Contains(a.Id));
            foreach (var area in areas)
            {
                user.DeliveryAreaAssignments.Add(new DeliveryAreaAssignment
                {
                    DeliveryId = user.Id,
                    AreaId = area.Id,
                });
            }
            await _unitOfWork.Complete();
            message = string.Format(_localization[JsonKey.UpdateSucess], model.Username);
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #region Edit Employee
        [HttpPut]
        [Route("/api/Users/EditEmployee/", Name = "EditEmployee")]
        [ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> EditEmployee([FromForm] EditEmployeeRequest model)
        {
            string message = string.Empty;
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (User.IsInRole(AppRoles.Merchant))
                model.MerchantId = User.GetUserId()!.Value;
            else if (User.IsInRole(AppRoles.Admin))
            {
                if (model.MerchantId <= 0)
                {
                    message = string.Format(_localization[JsonKey.InvalidData], "MerchantId");
                    return BadRequest(new ApiResponse<string>(message, false));
                }
            }
            else
            {
                message = _localization[JsonKey.NotAuthorized];
                return StatusCode(403, new ApiResponse<string>(message, false));
            }

            var (merchant, errorResult) = await ValidateMerchantAsync(model.MerchantId);
            if (errorResult != null)
                return errorResult;

            var result = await _authService.EditUser(model);
            if (!result.IsAuthenticated)
                return StatusCode(500, new ApiResponse<string>(result.Message!, false));
            SetRefreshTokenInCookie(result.RefreshToken!, result.RefreshTokenExpiration);

            var user = await _userManager.FindByIdAsync(result.Id.ToString());
            if (user == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"UserId: {result.Id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            user.BusinessAssignments.Clear();
            await AssignBusinessesToEmployeeAsync(user, model.MerchantId, model.BusinessIds);

            message = string.Format(_localization[JsonKey.UpdateSucess], model.Username);
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #endregion

        #region User Gets

        #region Get All
        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllUsers([FromBody] UserSpecParams specParams)
        {
            var query = _userRepository.AsQueryable();

            if (!string.IsNullOrEmpty(specParams.RoleName))
            {
                var userIdsInRole = await _userManager.GetUsersInRoleAsync(specParams.RoleName);
                var ids = userIdsInRole.Select(u => u.Id.ToString()).ToList();
                query = query.Where(u => ids.Contains(u.Id.ToString()));
            }

            var projectedQuery = query.ProjectToType<UserResponse>()
                                      .DynamicSearch(specParams)
                                      .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await projectedQuery.CountAsync();

            var data = !specParams.isPagingEnabled
                ? await projectedQuery.ToListAsync()
                : await projectedQuery.Skip((specParams.pageIndex - 1) * specParams.pageSize)
                                      .Take(specParams.pageSize)
                                      .ToListAsync();

            foreach (var user in data)
            {
                var appUser = await _userManager.FindByIdAsync(user.Id.ToString()!);
                var roleNames = await _userManager.GetRolesAsync(appUser!);
                var roles = await _roleManager.Roles.Where(r => roleNames.Contains(r.Name!)).ToListAsync();
                user.Roles = _mapper.Map<List<RoleResponse>>(roles);
            }

            var pagedResult = new Pagination<UserResponse>(
                specParams.pageIndex,
                specParams.pageSize,
                data.Count,
                data,
                totalItems
            );

            return Ok(pagedResult);
        }

        [HttpPost("[action]")]
        public async Task<IActionResult> GetAllMerchants([FromBody] BaseSpecPrams<MerchantDto> specParams)
        {
            var result = await _userQueryService.GetUsersByRoleAsync<MerchantDto>(specParams, AppRoles.Merchant);
            return Ok(result);
        }

        [HttpPost("[action]")]
        public async Task<IActionResult> GetAllDeliveries([FromBody] BaseSpecPrams<DeliveryDto> specParams)
        {
            var result = await _userQueryService.GetUsersByRoleAsync<DeliveryDto>(specParams, AppRoles.Delivery);
            return Ok(result);
        }

        [HttpPost("[action]")]
        public async Task<IActionResult> GetAllEmployees([FromBody] BaseSpecPrams<EmployeeDto> specParams)
        {
            Expression<Func<User, bool>>? merchantFilter = null;

            if (User.IsInRole(AppRoles.Merchant))
            {
                var merchantId = User.GetUserId()!.Value;
                merchantFilter = u => u.BusinessAssignments.Any(b => b.Business.MerchantId == merchantId);
            }

            var result = await _userQueryService.GetUsersByRoleAsync<EmployeeDto>(specParams, AppRoles.Employee, merchantFilter);
            return Ok(result);
        }
        #endregion

        #region Get User Info, User By Id, Merchant By Id, Employee By Id, Delivery By Id
        [HttpGet]
        [Route("/api/Users/GetUserInfo/", Name = "GetUserInfo")]
        [ProducesResponseType(typeof(UserResponse), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetUserInfo()
        {
            var user = await _userRepository.AsQueryable()
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == User.GetUserId()!.Value);

            var userResponse = _mapper.Map<UserResponse>(user!);
            userResponse.Roles = _mapper.Map<List<RoleResponse>>(user!.UserRoles.Select(ur => ur.Role).ToList());

            return Ok(userResponse);
        }

        [HttpGet]
        [Route("/api/Users/GetUserById/", Name = "GetUserById")]
        [ProducesResponseType(typeof(ApiResponse<UserResponse>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetUserById([FromQuery] int id)
        {
            var user = await _userRepository.AsQueryable()
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"UserId: {id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            var userDto = _mapper.Map<UserResponse>(user);
            userDto.Roles = _mapper.Map<List<RoleResponse>>(user.UserRoles.Select(ur => ur.Role).ToList());

            return StatusCode(200, new ApiResponse<UserResponse>(userDto));
        }

        [HttpGet]
        [Route("/api/Users/GetMerchantById/", Name = "GetMerchantById")]
        [ProducesResponseType(typeof(ApiResponse<MerchantDto>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetMerchantById([FromQuery] int id)
        {
            var user = await _userRepository.AsQueryable()
                .FirstOrDefaultAsync(u => u.Id == id && u.UserRoles.Any(ur => ur.Role.Name == AppRoles.Merchant));
            if (user == null)
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"MerchantId: {id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            var merchantDto = _mapper.Map<MerchantDto>(user);
            return StatusCode(200, new ApiResponse<MerchantDto>(merchantDto));
        }
        [HttpGet]
        [Route("/api/Users/GetEmployeeById/", Name = "GetEmployeeById")]
        [ProducesResponseType(typeof(ApiResponse<EmployeeDto>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetEmployeeById([FromQuery] int id)
        {
            var user = await _userRepository.AsQueryable()
                .Include(u => u.Merchant)
                .Include(u => u.BusinessAssignments)
                    .ThenInclude(ba => ba.Business)
                .FirstOrDefaultAsync(u => u.Id == id && u.UserRoles.Any(ur => ur.Role.Name == AppRoles.Employee));
            if (user == null)
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"EmployeeId: {id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            var employeeDto = _mapper.Map<EmployeeDto>(user);
            return StatusCode(200, new ApiResponse<EmployeeDto>(employeeDto));
        }
        [HttpGet]
        [Route("/api/Users/GetDeliveryById/", Name = "GetDeliveryById")]
        [ProducesResponseType(typeof(ApiResponse<DeliveryDto>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetDeliveryById([FromQuery] int id)
        {
            var user = await _userRepository.AsQueryable()
                .FirstOrDefaultAsync(u => u.Id == id && u.UserRoles.Any(ur => ur.Role.Name == AppRoles.Delivery));
            if (user == null)
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"DeliveryId: {id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            var deliveryDto = _mapper.Map<DeliveryDto>(user);
            return StatusCode(200, new ApiResponse<DeliveryDto>(deliveryDto));
        }
        #endregion

        #endregion

        #region Delete User
        [HttpDelete]
        [Route("/api/Users/DeleteUser/", Name = "DeleteUser")]
        [ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> DeleteUser(int id)
        {
            string message = string.Empty;
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"UserId: {id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                message = string.Join(", ", result.Errors.Select(e => e.Description));
                return StatusCode(500, new ApiResponse<string>(message, false));
            }
            message = string.Format(_localization[JsonKey.deleteSucess], user.UserName);
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #region Add To Role
        [HttpPost]
        [Route("/api/Users/AddUserToRole/", Name = "AddUserToRole")]
        [ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> AddUserToRole([FromBody] UserRoleRequest model)
        {
            string message = string.Empty;

            var user = _userManager.Users.FirstOrDefault(x => x.Id == model.UserId);
            if (user == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], model.UserId);
                return StatusCode(404, new ApiResponse<string>(message, false));
            }
            var rolesToRemove = await _userManager.GetRolesAsync(user);
            foreach (var role in rolesToRemove)
            {
                var result = await _userManager.RemoveFromRoleAsync(user, role);
            }

            foreach (var roleId in model.RoleIds)
            {
                var role = await _roleManager.FindByIdAsync(roleId.ToString());
                if (role is not null)
                {
                    await _userManager.AddToRoleAsync(user, role.Name!);
                }
            }
            await _unitOfWork.Complete();

            message = string.Format(_localization[JsonKey.AddSucess], model.UserId);
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
        #endregion

        #region Refresh Token
        private void SetRefreshTokenInCookie(string refreshToken, DateTime expires)
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Expires = expires.ToLocalTime(),
                Secure = true,
                IsEssential = true,
                SameSite = SameSiteMode.None
            };

            Response.Cookies.Append("refreshToken", refreshToken, cookieOptions);
        }
        #endregion

        #region Private Method
        private async Task AssignBusinessesToEmployeeAsync(User user, int merchantId, List<int>? businessIds)
        {
            var ids = businessIds ?? [];
            if (!ids.Any())
                return;

            var businesses = await _businessRepository
                .AsQueryable(x => ids.Contains(x.Id) && x.MerchantId == merchantId)
                .ToListAsync();

            foreach (var business in businesses)
            {
                user.BusinessAssignments.Add(new BusinessAssignment
                {
                    BusinessId = business.Id,
                    UserId = user.Id
                });
            }
        }

        private async Task<(User? merchant, IActionResult? errorResult)> ValidateMerchantAsync(int merchantId)
        {
            var merchant = await _userManager.FindByIdAsync(merchantId.ToString());
            if (merchant is null)
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"MerchantId: {merchantId}");
                return (null, StatusCode(404, new ApiResponse<string>(message, false)));
            }

            var isMerchant = await _userManager.IsInRoleAsync(merchant, AppRoles.Merchant);
            if (!isMerchant)
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"MerchantId: {merchantId}");
                return (null, StatusCode(404, new ApiResponse<string>(message, false)));
            }

            return (merchant, null);
        }

        #endregion
    }
}
