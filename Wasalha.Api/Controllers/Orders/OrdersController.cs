
using Templete.Application.Services;

namespace Wasalha.Api.Controllers.Orders
{
    public class OrdersController : BaseApiController<Order, OrderDto, OrderRequestDto>
    {
        #region Proprites
        public readonly IOrderService _orderService;
        private readonly IBaseRepository<Business> _businessRepository;
        private readonly IBaseRepository<BusinessAssignment> _businessAssignmentRepository;
        private readonly IBaseRepository<Area> _areaRepository;
        private readonly IBaseRepository<User> _userRepository;
        private readonly IBaseRepository<OrderFinancial> _orderFinancialRepository;
        private readonly IBaseRepository<OrderStatusHistory> _orderStatusHistoryRepository;
        public OrdersController(IServiceProvider _serviceProvider, IStringLocalizer<Order> localization, IBaseRepository<Business> businessRepository, IBaseRepository<Area> areaRepository, IBaseRepository<User> userRepository, IBaseRepository<OrderFinancial> orderFinancialRepository, IOrderService orderService, IBaseRepository<OrderStatusHistory> orderStatusHistoryRepository, IBaseRepository<BusinessAssignment> businessAssignmentRepository) : base(_serviceProvider, localization)
        {
            _businessRepository = businessRepository;
            _areaRepository = areaRepository;
            _userRepository = userRepository;
            _orderFinancialRepository = orderFinancialRepository;
            _orderService = orderService;
            _orderStatusHistoryRepository = orderStatusHistoryRepository;
            _businessAssignmentRepository = businessAssignmentRepository;
        }
        #endregion

        #region Read
        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllOrdersByBusinessId([FromBody] BaseSpecPrams<OrderDto> specParams, int businessId)
        {
            var currentUser = User.GetUserId();

            if (User.IsInRole(AppRoles.Merchant))
            {
                var business = await _businessRepository.GetAsync(b => b.Id == businessId && b.MerchantId == currentUser);
                if (business == null)
                {
                    var message = string.Format(_localization[JsonKey.NotFound], $"BusinessId: {businessId}");
                    return StatusCode(404, new ApiResponse<string>(message));
                }
            }

            var query = _baseRepository.AsQueryable(x => x.BusinessId == businessId && x.Business.MerchantId == currentUser)
                                        .ProjectToType<OrderDto>()
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);
            int totalItems = await query.CountAsync();
            var data = new List<OrderDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                   .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                   .Take(specParams.pageSize)
                   .ToListAsync();
            var pagedResult = new Pagination<OrderDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllOrdersByMerchantId([FromBody] BaseSpecPrams<OrderDto> specParams, int? merchantId)
        {
            var currentUser = User.GetUserId();
            if (User.IsInRole(AppRoles.Merchant))
                merchantId = currentUser;

            var query = _baseRepository.AsQueryable(x => x.Business.MerchantId == merchantId)
                                        .ProjectToType<OrderDto>()
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await query.CountAsync();
            var data = new List<OrderDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                   .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                   .Take(specParams.pageSize)
                   .ToListAsync();
            var pagedResult = new Pagination<OrderDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllOrdersByDeliveryId([FromBody] BaseSpecPrams<OrderDto> specParams, int? deliveryId)
        {
            if (User.IsInRole(AppRoles.Delivery))
                deliveryId = User.GetUserId();

            var query = _baseRepository.AsQueryable(x => x.DeliveryId == deliveryId)
                                        .ProjectToType<OrderDto>()
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await query.CountAsync();
            var data = new List<OrderDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                   .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                   .Take(specParams.pageSize)
                   .ToListAsync();
            var pagedResult = new Pagination<OrderDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllOrderStatusHistoryByOrderId(int orderId, [FromBody] BaseSpecPrams<OrderStatusHistoryDto> specParams)
        {
            var order = await _baseRepository.AsQueryable()
                    .Include(o => o.StatusHistory)
                    .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                var message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {orderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            var query = _orderStatusHistoryRepository.AsQueryable(o => o.OrderId == orderId)
                                        .ProjectToType<OrderStatusHistoryDto>()
                                        .DynamicSearch(specParams)
                                        .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await query.CountAsync();
            var data = new List<OrderStatusHistoryDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                   .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                   .Take(specParams.pageSize)
                   .ToListAsync();
            var pagedResult = new Pagination<OrderStatusHistoryDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }
        #endregion

        #region Write
        public override async Task<IActionResult> Add([FromBody] OrderRequestDto request)
        {
            var currentUser = User.GetUserId();
            var message = string.Empty;

            var hasAccess = await _businessAssignmentRepository.AsQueryable()
                .AnyAsync(x => x.UserId == currentUser && x.BusinessId == request.BusinessId);

            if (!hasAccess)
            {
                message = _localization[JsonKey.NotAuthorized];
                return StatusCode(401, new ApiResponse<string>(message, false));
            }

            var business = await _businessRepository.GetAsync(b => b.Id == request.BusinessId && (b.MerchantId == currentUser || hasAccess));
            if (business == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"BusinessId: {request.BusinessId}");
                return StatusCode(404, new ApiResponse<string>(message));
            }

            var area = await _areaRepository.AsQueryable()
                .Include(a => a.DeliveryAreaAssignments)
                .ThenInclude(daa => daa.Delivery)
                .FirstOrDefaultAsync(a => a.Id == request.AreaId);

            if (area == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"AreaId: {request.AreaId}");
                return StatusCode(404, new ApiResponse<string>(message));
            }

            var order = request.Adapt<Order>();
            order.AreaId = request.AreaId;

            var availableDeliveries = area.DeliveryAreaAssignments.Select(d => d.Delivery).ToList();

            if (availableDeliveries.Count == 1)
            {
                var delivery = availableDeliveries.First();
                order.DeliveryId = delivery.Id;
                order.DeliveryStatus = DeliveryStatus.OutForDelivery;

                order.StatusHistory.Add(new OrderStatusHistory
                {
                    Status = DeliveryStatus.OutForDelivery,
                    Note = "تم إسناد الأوردر تلقائيًا للسائق",
                });
            }
            else
            {
                order.DeliveryStatus = DeliveryStatus.Pending;
                order.StatusHistory.Add(new OrderStatusHistory
                {
                    Status = DeliveryStatus.Pending,
                    Note = "تم اضافة الاوردر",
                });
            }

            await _baseRepository.AddAsync(order);
            await _unitOfWork.Complete();

            message = string.Format(_localization[JsonKey.AddSucess], $"OrderId: {order.Id}");
            return StatusCode(200, new ApiResponse<string>(message));
        }

        public override async Task<IActionResult> Update(int id, [FromBody] OrderRequestDto request)
        {
            var message = string.Empty;
            var order = await _baseRepository.AsQueryable()
                    .Include(o => o.Area)
                    .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {id}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            if (order.DeliveryStatus != DeliveryStatus.Pending)
            {
                message = string.Format(_localization[JsonKey.ConnotUpdate], id);
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            if (request.AreaId != order.AreaId)
            {
                var area = await _areaRepository.GetAsync(a => a.Id == request.AreaId);
                if (area == null)
                {
                    message = string.Format(_localization[JsonKey.NotFound], $"AreaId: {request.AreaId}");
                    return StatusCode(404, new ApiResponse<string>(message, false));
                }
                order.AreaId = request.AreaId;
                order.DeliveryPrice = area.DeliveryPrice;
            }

            return await base.Update(id, request);
        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> AssignOrderToDelivery([FromBody] AssignDeliveryDto request)
        {
            var result = await _orderService.AssignOrderToDeliveryAsync(request);
            return StatusCode(result.StatusCode, result);

        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> UpdateOrderStatus([FromQuery] UpdateOrderStatusDto dto)
        {
            var userId = User.GetUserId();
            var result = await _orderService.UpdateOrderStatusAsync(dto, userId!.Value);
            return StatusCode(result.StatusCode, result);
        }
        #endregion
    }
}