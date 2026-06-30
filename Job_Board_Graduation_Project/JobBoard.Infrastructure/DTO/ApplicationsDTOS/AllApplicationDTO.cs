using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.ApplicationsDTOS
{
    public class AllApplicationDTO
    {
        [Required(ErrorMessage = "Application ID is required to link the score")]
        public Guid ApplicationId { get; set; }
        [Range(0, 100, ErrorMessage = "Resume match score must be between 0 and 100")]
        public double ResumeMatchScore { get; set; }

        [Range(0, 100, ErrorMessage = "Interview score must be between 0 and 100")]
        public double InterviewScore { get; set; }

        [Range(0, 100, ErrorMessage = "Overall score must be between 0 and 100")]
        public double OverallScore { get; set; }
        [Required(ErrorMessage = "Job ID is required to process the application")]
        public Guid JobId { get; set; }
        public string JobTitle { get; set; }
        [Required(ErrorMessage = "Application status must be specified")]
        [StringLength(50, ErrorMessage = "Status description cannot exceed 50 characters")]
        public string Status { get; set; }
        [Required]
        [DataType(DataType.DateTime)]
        public DateTime AppliedAt { get; set; } = DateTime.UtcNow;
        public string CompanyName { get; set; }
        public  DateTime? CompletedAt { get; set; }
        public string? RejectionReason { get; set; }

    }
}
