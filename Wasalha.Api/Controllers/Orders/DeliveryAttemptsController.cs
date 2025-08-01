

namespace Wasalha.Api.Controllers.Orders
{
    public class DeliveryAttemptsController : BaseApiController<DeliveryAttempt, DeliveryAttemptDto, DeliveryAttemptRequestDto>
    {
        private readonly IBaseRepository<Order> _orderRepository;
        private readonly IBaseRepository<OrderFinancial> _orderFinancialRepository;
        public DeliveryAttemptsController(IServiceProvider _serviceProvider, IStringLocalizer<DeliveryAttempt> localization, IBaseRepository<Order> orderRepository, IBaseRepository<OrderFinancial> orderFinancialRepository) : base(_serviceProvider, localization)
        {
            _orderRepository = orderRepository;
            _orderFinancialRepository = orderFinancialRepository;
        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllDeliveryAttemptsByOrderId([FromBody] BaseSpecPrams<DeliveryAttemptDto> specParams, int orderId)
        {
            var message = string.Empty;
            var userId = User.GetUserId();
            var query = _orderRepository.AsQueryable()
                .Include(x => x.Area)
                .Include(x => x.Business)
                    .ThenInclude(x => x.Merchant)
                .Include(x => x.DeliveryAttempts)
                .Where(x => x.Id == orderId)
                .SelectMany(x => x.DeliveryAttempts)
                .ProjectToType<DeliveryAttemptDto>()
                .DynamicSearch(specParams)
                .DynamicSort(specParams.SortColumn, specParams.SortDirection);

            int totalItems = await query.CountAsync();
            var data = new List<DeliveryAttemptDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                    .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                    .Take(specParams.pageSize)
                    .ToListAsync();
            var pagedResult = new Pagination<DeliveryAttemptDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }

        public override async Task<IActionResult> Add([FromBody] DeliveryAttemptRequestDto request)
        {
            var message = string.Empty;
            var userId = User.GetUserId();

            var order = await _orderRepository.AsQueryable()
                .Include(x => x.Area)
                .Include(x => x.Business)
                    .ThenInclude(x => x.Merchant)
                .Include(x => x.DeliveryAttempts)
                .FirstOrDefaultAsync(x => x.Id == request.OrderId && x.Business.MerchantId == userId);

            if (order == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"OrderId: {request.OrderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            if (order.DeliveryStatus != DeliveryStatus.Cancelled)
            {
                message = _localization[JsonKey.InvalidDeliveryStatus];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            var deliveryAttempt = request.Adapt<DeliveryAttempt>();
            deliveryAttempt.AttemptNumber = order.DeliveryAttempts.Count + 1;
            deliveryAttempt.AttemptDate = DateTime.Now;
            if(request.Payer == Payer.Free)
            {
                // دي للوردر الواحد بس
                var allowedFreeAttempts = order.Business.Merchant.FreeDeliveryRetries;
                var usedFreeAttempts = order.DeliveryAttempts.Count(x => x.IsFree);

                if (usedFreeAttempts >= allowedFreeAttempts)
                {
                    message = _localization[JsonKey.DeliveryAttemptsExceeded];
                    return StatusCode(400, new ApiResponse<string>(message));
                }

                deliveryAttempt.IsFree = true;
                deliveryAttempt.DeliveryPrice = 0;
            }
            else
            {
                deliveryAttempt.IsFree = false;
                deliveryAttempt.DeliveryPrice = order.Area.DeliveryPrice;
                deliveryAttempt.Payer = request.Payer;
                //var orderFinancial = await _orderFinancialRepository.AsQueryable()
                //    .FirstOrDefaultAsync(x => x.OrderId == order.Id);

                //if (orderFinancial == null)
                //{
                //    message = string.Format(_localization[JsonKey.NotFound], $"OrderFinancial for OrderId: {order.Id}");
                //    return StatusCode(404, new ApiResponse<string>(message, false));
                //}

                //orderFinancial.TotalAmount += deliveryAttempt.DeliveryPrice;
                //orderFinancial.DeliveryShare += deliveryAttempt.DeliveryPrice;

                //_orderFinancialRepository.Update(orderFinancial);
            }

            // TODO: Handle payment logic

            order.DeliveryStatus = DeliveryStatus.Pending;
            order.DeliveryId = null;
            _orderRepository.Update(order);

            await _baseRepository.AddAsync(deliveryAttempt);
            await _unitOfWork.Complete();
            message = string.Format(_localization[JsonKey.AddSucess], $"Delivery Attempt: {deliveryAttempt.Id}");
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
    }
}
