using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models
{
    public class Order
    {
        [Key]
        public int OrderId { get; set; }

        [Required]
        public string CustomerName { get; set; } = string.Empty;

        [Required]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required]
        public string CustomerAddress { get; set; } = string.Empty;

        [Required]
        public string CustomerPhone { get; set; } = string.Empty;

        public DateTime OrderDate { get; set; } = DateTime.Now;

        public decimal TotalAmount { get; set; }

        public string PaymentMethod { get; set; } = "Cash on Delivery";

        public string Status { get; set; } = "Pending";
        public decimal DeliveryCharge { get; set; }

        // ✅ Tracking Number
        public string TrackingNumber { get; set; } = Guid.NewGuid().ToString().Substring(0, 8).ToUpper();

        // ✅ Estimated Delivery Date
        public DateTime EstimatedDeliveryDate { get; set; } = DateTime.Now.AddDays(5); // default 5 days

        // Cash-on-Delivery is collected by the delivery man at drop-off, so
        // "delivered" and "paid" are two separate events - the delivery man
        // confirms payment once the order is already Delivered.
        public string PaymentStatus { get; set; } = "Unpaid";
        public DateTime? PaymentConfirmedAt { get; set; }

        // Delivery assignment
        public int? AssignedDeliveryManId { get; set; }
        public virtual User? AssignedDeliveryMan { get; set; }

        // Navigation property
        public virtual List<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}
