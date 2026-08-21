using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Ecommerce.Models
{
    public class Feedback
    {
        public int FeedbackId { get; set; }

        [Required]
        public int ? OrderId { get; set; }  // Which order this feedback is for

        [Required]
        public string CustomerName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required, MaxLength(500)]
        public string Message { get; set; } = string.Empty;

        public int Rating { get; set; } = 5; // Optional star rating 1-5

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation property
        [ValidateNever]
        public Order? Order { get; set; }
    }
}
