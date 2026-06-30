using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.JobDTOS
{
    public class CreateJobDTO
    {

        [Required]
        public Guid CategoryId { get; set; }

        [Required(ErrorMessage = "Job title is required")]
        [StringLength(200, MinimumLength = 5)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Full description is required for AI analysis")]
        [StringLength(5000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Summary { get; set; }
        public Guid? CompanyId { get; set; } // Optional for individual publishers
        [Required]
        public int JobType { get; set; }

        [Required(ErrorMessage = "Salary range is required (e.g., $500 - $800 or 20,000 EGP)")]
        [StringLength(100)]
        public string SalaryRange { get; set; } = string.Empty;

        [Required(ErrorMessage = "Location is required (e.g., Remote, Cairo)")]
        public string Location { get; set; } = string.Empty; //Address

        [Required]
        [DataType(DataType.Date)]
        public DateTime Deadline { get; set; }
        public List<Guid> SkillIds { get; set; } = new List<Guid>();
    }
}
