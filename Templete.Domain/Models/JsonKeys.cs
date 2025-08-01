namespace Templete.Domain.Models
{
    public static class JsonKey
    {
        #region Private Property
        private static string Success => "Success";
        private static string Error => "Error";
        #endregion

        public static string SomeError => $"{Error}.500";
        public static string AlreadyExist => $"{Error}.501";
        public static string InvalidUsername => $"{Error}.502";
        public static string InvalidUsernameOrPassword => $"{Error}.503";
        public static string InvalidUserIdOrRole => $"{Error}.504";
        public static string AlreadyReserved => $"{Error}.505";
        public static string NotAccess => $"{Error}.506";
        public static string EmailNotConfirmed => $"{Error}.507";
        public static string InvalidOTP => $"{Error}.508";
        public static string NotHaveEmail => $"{Error}.509";
        public static string ArOrEnAlreadyExist => $"{Error}.510";

        public static string CannotAcceptOrder => "Error.511";
        public static string CannotRejectOrder => "Error.512";
        public static string CannotMarkAsDelivered => "Error.513";
        public static string CannotMarkAsCustomerDidNotReceive => "Error.514";
        public static string UnknownDeliveryAction => "Error.515";
        public static string ConnotUpdate => "Error.516";
        public static string CannotAssignOrder => "Error.517";
        public static string MustSpecifyPaymentStatus => "Error.518";
        public static string DeliveryAttemptsExceeded => "Error.519";
        public static string InvalidDeliveryStatus => "Error.520";
        public static string OrderNotDelivered => "Error.521";
        public static string FreeReturnLimitReached => "Error.522";

        public static string NotAuthorized => $"{Error}.401";
        public static string NotFound => $"{Error}.404";
        public static string InvalidData => $"{Error}.405";
        public static string AddSucess => $"{Success}.200";
        public static string UpdateSucess => $"{Success}.201";
        public static string deleteSucess => $"{Success}.202";
        public static string SignOut => $"{Success}.203";
        public static string ConfirmSuccess => $"{Success}.204";
        public static string Login => $"{Success}.205";

        public static string mediaError => $"{Error}.501";
        public static string quantityNotAvailable => $"{Error}.406";
        public static string couponExpired => $"{Error}.407";
        public static string couponUsageExceeded => $"{Error}.408";
        public static string couponNotApplicable => $"{Error}.409";
        public static string DeliveryEarningPerOrderRequired => $"{Error}.410";
        public static string NotMerchant => $"{Error}.411";


    }
}
