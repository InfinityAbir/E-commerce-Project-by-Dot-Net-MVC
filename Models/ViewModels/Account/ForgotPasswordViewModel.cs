using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models.ViewModels.Account
{
    public class ForgotPasswordViewModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Registered Email")]
        public string Email { get; set; }
    }
}
