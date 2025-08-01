

using Azure.Core;
using Templete.Domain.Entities;

namespace Wasalha.Api.Controllers.Orders
{
    public class ReturnOrderAttemptController : BaseApiController<ReturnOrderAttempt, ReturnOrderAttemptDto, ReturnOrderAttemptRequestDto>
    {
        private readonly IBaseRepository<ReturnOrder> _returnOrderRepository;
        public ReturnOrderAttemptController(IServiceProvider _serviceProvider, IStringLocalizer<ReturnOrderAttempt> localization, IBaseRepository<ReturnOrder> returnOrderRepository) : base(_serviceProvider, localization)
        {
            _returnOrderRepository = returnOrderRepository;
        }

        [HttpPost("[action]")]
        [ProducesResponseType(typeof(string), (int)HttpStatusCode.Unauthorized)]
        public async Task<IActionResult> GetAllReturnOrderAttemptsByReturnOrderId([FromBody] BaseSpecPrams<ReturnOrderAttemptDto> specParams, int returnOrderId)
        {
            var message = string.Empty;
            var userId = User.GetUserId();
            var query = _baseRepository.AsQueryable()
                .Where(x => x.ReturnOrderId == returnOrderId)
                .ProjectToType<ReturnOrderAttemptDto>()
                .DynamicSearch(specParams)
                .DynamicSort(specParams.SortColumn, specParams.SortDirection);
            int totalItems = await query.CountAsync();
            var data = new List<ReturnOrderAttemptDto>();
            if (!specParams.isPagingEnabled)
                data = await query.ToListAsync();
            else
                data = await query
                    .Skip((specParams.pageIndex - 1) * specParams.pageSize)
                    .Take(specParams.pageSize)
                    .ToListAsync();
            var pagedResult = new Pagination<ReturnOrderAttemptDto>(
                            specParams.pageIndex,
                            specParams.pageSize,
                            data.Count,
                            data,
                            totalItems
            );
            return Ok(pagedResult);
        }

        public override async Task<IActionResult> Add([FromBody] ReturnOrderAttemptRequestDto request)
        {
            var message = string.Empty;
            var userId = User.GetUserId();

            var returnOrder = await _returnOrderRepository.AsQueryable()
                .Include(x => x.Order)
                    .ThenInclude(x => x.Business)
                    .ThenInclude(x => x.Merchant)
                .Include(x => x.ReturnAttempts)
                .FirstOrDefaultAsync(x => x.Id == request.ReturnOrderId && x.Order.Business.MerchantId == userId);

            if (returnOrder == null)
            {
                message = string.Format(_localization[JsonKey.NotFound], $"ReturnOrderId: {request.ReturnOrderId}");
                return StatusCode(404, new ApiResponse<string>(message, false));
            }

            if (returnOrder.DeliveryStatus != ReturnDeliveryStatus.Pending)
            {
                message = _localization[JsonKey.InvalidDeliveryStatus];
                return StatusCode(400, new ApiResponse<string>(message, false));
            }

            var returnOrderAttempt = request.Adapt<ReturnOrderAttempt>();
            returnOrderAttempt.AttemptNumber = returnOrder.ReturnAttempts.Count + 1;

            returnOrderAttempt.AttemptDate = DateTime.Now;
            if (request.Payer == Payer.Free)
            {
                // دي للوردر الواحد بس
                var allowedFreeAttempts = returnOrder.Order.Business.Merchant.FreeDeliveryRetries;
                var usedFreeAttempts = returnOrder.ReturnAttempts.Count(x => x.IsFree);

                if (usedFreeAttempts >= allowedFreeAttempts)
                {
                    message = _localization[JsonKey.DeliveryAttemptsExceeded];
                    return StatusCode(400, new ApiResponse<string>(message));
                }

                returnOrderAttempt.IsFree = true;
                returnOrderAttempt.DeliveryPrice = 0;
            }
            else
            {
                returnOrderAttempt.IsFree = false;
                returnOrderAttempt.DeliveryPrice = returnOrder.Order.Area.DeliveryPrice;
                returnOrderAttempt.Payer = request.Payer;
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

            returnOrder.DeliveryStatus = ReturnDeliveryStatus.Pending;
            returnOrder.DeliveryId = null;
            _returnOrderRepository.Update(returnOrder);

            await _baseRepository.AddAsync(returnOrderAttempt);
            await _unitOfWork.Complete();
            message = string.Format(_localization[JsonKey.AddSucess], $"Return Attempt: {returnOrderAttempt.Id}");
            return StatusCode(200, new ApiResponse<string>(message, true));
        }
    }
}