

using Templete.Application.Services;

namespace Wasalha.Api.Controllers.Orders
{
    public class ReturnOrderController : BaseApiController<ReturnOrder, ReturnOrderDto, ReturnOrderRequestDto>
    {
        #region Properites
        private readonly IOrderService _orderService;
        private readonly IBaseRepository<Order> _orderReposirtory;
        private readonly IBaseRepository<BusinessAssignment> _businessAssignmentRepository;

        public ReturnOrderController(IServiceProvider _serviceProvider, IStringLocalizer<ReturnOrder> localization, IBaseRepository<Order> orderReposirtory, IBaseRepository<BusinessAssignment> businessAssignmentRepository, IOrderService orderService) : base(_serviceProvider, localization)
        {
            _orderReposirtory = orderReposirtory;
            _businessAssignmentRepository = businessAssignmentRepository;
            _orderService = orderService;
        }
        #endregion

        #region Read
        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllReturnOrdersByOrderId([FromBody] BaseSpecPrams<ReturnOrderDto> specParams, int orderId)
        {
            var message = string.Empty;
            var userId = User.GetUserId();
            var query = _baseRepository.AsQueryable()
                .Where(x => x.OrderId == orderId)
                .ProjectToType<ReturnOrderDto>()
                .DynamicSearch(specParams)
                .DynamicSort(specParams.SortColumn, specParams.SortDirection);
            int totalItems = await query.CountAsync();
            var data = new List<ReturnOrderDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                    .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                    .Take(specParams.pageSize)
                    .ToListAsync();
            var pagedResult = new Pagination<ReturnOrderDto>(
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
        public override async Task<IActionResult> Add([FromBody] ReturnOrderRequestDto request)
        {
            var userId = User.GetUserId();
            var message = string.Empty;

            var order = await _orderReposirtory.AsQueryable()
                .Include(x => x.Business)
                .Include(x => x.Area)
                .FirstOrDefaultAsync(x => x.Id == request.OrderId);

            if (order == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {request.OrderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            var employee = await _businessAssignmentRepository.AsQueryable()
                    .AnyAsync(x => x.UserId == userId && x.BusinessId == order.BusinessId);

            var hasAccess = order.Business.MerchantId == userId || employee;

            if (!hasAccess)
            {
                message = _localization[JsonKey.NotAuthorized];
                return StatusCode(401, new ApiResponse<string>(message, false));
            }

            if (order.DeliveryStatus != DeliveryStatus.Delivered)
            {
                message = _localization[JsonKey.OrderNotDelivered];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            var returnOrder = request.Adapt<ReturnOrder>();
            returnOrder.DeliveryStatus = ReturnDeliveryStatus.Pending;

            if (request.Payer == Payer.Free)
            {
                var allowFreeReturns = order.Business.Merchant.FreeReturnRetries;
                var usedFreeReturns = order.ReturnOrders?.Count(x => x.Payer == Payer.Free);
                if (usedFreeReturns >= allowFreeReturns)
                {
                    message = _localization[JsonKey.FreeReturnLimitReached];
                    return StatusCode(400, new ApiResponse<string>(message, false));
                }

                returnOrder.DeliveryPrice = 0;
            }
            else
                returnOrder.DeliveryPrice = order.DeliveryPrice;

            PopulateReturnOrderItems(request, order, returnOrder);

            returnOrder.StatusHistory.Add(new ReturnOrderStatusHistory
            {
                Status = ReturnDeliveryStatus.Pending,
                Notes = "تم إنشاء طلب المرتجع، بانتظار اسناده الي سائق "
            });

            await _baseRepository.AddAsync(returnOrder);
            await _unitOfWork.Complete();

            message = string.Format(_localization[JsonKey.AddSucess], $"ReturnOrder: {returnOrder.Id}");
            return StatusCode(200, new ApiResponse<string>(message, true));
        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> AssignOrderToReturn([FromBody] AssignReturnDto request)
        {
            var result = await _orderService.AssignOrderToReturnAsync(request);
            return StatusCode(result.StatusCode, result);
        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> UpdateReturnOrderStatus([FromQuery] UpdateReturnOrderStatusDto dto)
        {
            var userId = User.GetUserId();
            var result = await _orderService.UpdateReturnOrderStatusAsync(dto, userId!.Value);
            return StatusCode(result.StatusCode, result);
        }
        #endregion

        #region Private Method
        private static void PopulateReturnOrderItems(ReturnOrderRequestDto request, Order order, ReturnOrder returnOrder)
        {
            if (request.ReturnStatus == OrderReturnStatus.FullReturn)
            {
                returnOrder.ReturnItems = order.Items.Select(x => new ReturnOrderItem
                {
                    ItemType = x.ItemType,
                    QuantityReturned = x.Quantity,
                    Sensitivity = x.Sensitivity
                }).ToList();

                returnOrder.RefundAmount = order.OrderPrice;
                returnOrder.ExchangeAmount = 0;
            }
            else if (request.ReturnStatus == OrderReturnStatus.PartialReturn)
            {
                returnOrder.ReturnItems = request.ReturnItems.Select(x => new ReturnOrderItem
                {
                    ItemType = x.ItemType,
                    QuantityReturned = x.QuantityReturned,
                    Sensitivity = x.Sensitivity
                }).ToList();
            }
            else
            {
                returnOrder.ReturnItems = request.ReturnItems.Select(x => new ReturnOrderItem
                {
                    ItemType = x.ItemType,
                    QuantityReturned = x.QuantityReturned,
                    Sensitivity = x.Sensitivity
                }).ToList();

                returnOrder.ExchangeItems = request.ExchangeItems.Select(x => new ReturnExchangeItem
                {
                    ItemType = x.ItemType,
                    Quantity = x.QuantityExchanged,
                    Sensitivity = x.Sensitivity
                }).ToList();

                returnOrder.RefundAmount = request.RefundAmount;
                returnOrder.ExchangeAmount = request.ExchangeAmount;
            }
        }
        #endregion
    }
}
