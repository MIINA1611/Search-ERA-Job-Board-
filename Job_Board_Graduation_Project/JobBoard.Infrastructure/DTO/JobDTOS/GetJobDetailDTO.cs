using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.JobDTOS
{
    public class GetJobDetailDTO
    {

        [Key]
        public Guid Id { get; set; }
        public string PublisherName { get; set; }
        public string? PublisherId { get; set; }
        public Guid? CompanyId { get; set; }
        public string? CompanyName { get; set; }

        [Required(ErrorMessage = "Job title is required")]
        [StringLength(200, MinimumLength = 5)]
        public string Title { get; set; } = string.Empty;
        [Required(ErrorMessage = "Full description is required for AI analysis")]
        [StringLength(5000)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Salary range is required (e.g., $500 - $800 or 20,000 EGP)")]
        [StringLength(100)]
        public string SalaryRange { get; set; } = string.Empty;

        [Required(ErrorMessage = "Location is required (e.g., Remote, Cairo)")]
        public string Location { get; set; } = string.Empty;
        public string LogoCompanyURL { get; set; } = string.Empty;

        public double CompanyRating { get; set; }
        public DateTime CreatedAt { get; set; }
        
    }
}
