using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class Application
    {
        [Key]
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Job ID is required to process the application")]
        public Guid JobId { get; set; }

        [Required(ErrorMessage = "Profile ID is required to identify the applicant")]
        public Guid ProfileId { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime AppliedAt { get; set; } = DateTime.UtcNow;

        [Required(ErrorMessage = "Application status must be specified")]
        [StringLength(50, ErrorMessage = "Status description cannot exceed 50 characters")]
        public string Status { get; set; }
        // إضافة حقل سبب الرفض
        public string? RejectionReason { get; set; }
        // Navigation Properties
        [ForeignKey(nameof(JobId))]
        public virtual Job? Job { get; set; }

        [ForeignKey(nameof(ProfileId))]
        public virtual Profile? Profile { get; set; }

        public virtual ICollection<StatusHistory> StatusHistories { get; set; } = new HashSet<StatusHistory>();
        public virtual ICollection<ApplicationScore> ApplicationScores { get; set; } = new HashSet<ApplicationScore>();
        public virtual ICollection<InterviewSession> InterviewSessions { get; set; } = new HashSet<InterviewSession>();
    }
}
