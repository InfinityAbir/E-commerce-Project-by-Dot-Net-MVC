namespace Ecommerce.Helpers
{
    // Single source of truth for delivery zone labels/pricing - previously
    // hardcoded independently in OrderController.cs and Checkout.cshtml,
    // which could drift out of sync.
    public static class DeliveryPricing
    {
        public const string InsideDhaka = "Inside Dhaka";
        public const string OutsideDhaka = "Outside Dhaka";

        public const decimal InsideDhakaCharge = 60m;
        public const decimal OutsideDhakaCharge = 100m;

        public static decimal ChargeFor(string deliveryLocation) =>
            deliveryLocation == InsideDhaka ? InsideDhakaCharge : OutsideDhakaCharge;
    }
}
