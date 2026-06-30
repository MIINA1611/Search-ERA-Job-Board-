using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.CompanyReviewDTOS
{
    public class GetCompanyDetailsDTO
    {
        [Key]
        public Guid Id { get; set; }
        public string? NameOfEmoployer { get; set; }
        [Required]
        public string EmployerId { get; set; } = string.Empty; // FK to ApplicationUser

        [Required(ErrorMessage = "Company name is required")]
        [StringLength(200, MinimumLength = 2, ErrorMessage = "Company name must be between 2 and 200 characters")]
        public string CompanyName { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
        public string? Description { get; set; }

        [Url(ErrorMessage = "Please enter a valid URL for the logo")]
        public string? LogoUrl { get; set; }

        [StringLength(100)]
        public string? Industry { get; set; }

        [Url(ErrorMessage = "Please enter a valid website URL")]
        public string? Website { get; set; }
        // في جدول الـ Company
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }

        public int CountOfJobForThisCompany { get; set; }
    }
}
