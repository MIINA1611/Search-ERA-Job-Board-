using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace JobBoard.Domain.Model
{
    public class ApplicationUser : IdentityUser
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
        public string UserType { get; set; }  // Default to JobSeeker, can be changed to Employer or Admin as needed
        // Overriding PhoneNumber to enforce International Format (+CountryCodeNumber)
        [Phone(ErrorMessage = "Invalid phone number format")]
        [RegularExpression(@"^\+[1-9]\d{1,14}$", ErrorMessage = "Phone number must include country code (e.g., +20123456789)")]
        public override string? PhoneNumber { get; set; }
        
        public virtual Profile? Profile { get; set; }
        // One-to-Many Relationships:
        public virtual ICollection<Notification> Notifications { get; set; } = new HashSet<Notification>(); 
        public virtual ICollection<SearchHistory> SearchHistories { get; set; } = new HashSet<SearchHistory>(); 
        public virtual ICollection<SystemReport> SystemReports { get; set; } = new HashSet<SystemReport>(); 
        public virtual ICollection<Company> Companies { get; set; } = new HashSet<Company>();

    }
}
