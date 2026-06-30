using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.AccountDTO
{
    public class RegisterDTO
    {
        [Required(ErrorMessage = "First name is required")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "First name must be between 2 and 50 characters")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Last name is required")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Last name must be between 2 and 50 characters")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Status is required")]
        [Range(0, 5, ErrorMessage = "Status must be between 0 and 5")]
        public int CurrentStatus { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Overriding PhoneNumber to enforce International Format (+CountryCodeNumber)
        [Phone(ErrorMessage = "Invalid phone number format")]
        [RegularExpression(@"^\+[1-9]\d{1,14}$", ErrorMessage = "Phone number must include country code (e.g., +20123456789)")]
        public string? PhoneNumber { get; set; }
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long")]
        [DataType(DataType.Password)]
        public string Password { get; set; }
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]

        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; }

        [Required(ErrorMessage = "User type is required")]
        // بنجبر اليوزر يختار واحد من الاتنين دول بس عشان الرولز تتسجل صح
        [RegularExpression("^(JobSeeker|Employer)$", ErrorMessage = "User type must be either 'JobSeeker' or 'Employer'")]
        public string UserType { get; set; } = string.Empty;
    }
}
