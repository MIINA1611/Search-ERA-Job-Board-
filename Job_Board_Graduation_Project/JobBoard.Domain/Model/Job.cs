using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static JobBoard.Domain.Model.Helper;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;
using static System.Net.Mime.MediaTypeNames;

namespace JobBoard.Domain.Model
{
    public class Job
    {
        [Key]
        public Guid Id { get; set; }

        public string? PublisherId { get; set; }

        public Guid? CompanyId { get; set; }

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

        [Required]
        public int JobType { get; set; }

        [Required(ErrorMessage = "Salary range is required (e.g., $500 - $800 or 20,000 EGP)")]
        [StringLength(100)]
        public string SalaryRange { get; set; } = string.Empty;

        [Required(ErrorMessage = "Location is required (e.g., Remote, Cairo)")]
        public string Location { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime Deadline { get; set; }

        [Required]
        public int Status { get; set; } 

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // --- Navigation Properties ---

        [ForeignKey(nameof(CompanyId))]
        public virtual Company? Company { get; set; }

        [ForeignKey(nameof(CategoryId))]
        public virtual Category? Category { get; set; }

        [ForeignKey(nameof(PublisherId))]
        public virtual ApplicationUser? Publisher { get; set; }
        public virtual ICollection<Application> Applications { get; set; } = new HashSet<Application>();
        public virtual ICollection<JobSkill> JobSkills { get; set; } = new HashSet<JobSkill>();
    }
}
