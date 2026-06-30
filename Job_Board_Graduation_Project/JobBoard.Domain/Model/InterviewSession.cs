using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace JobBoard.Domain.Model
{

    public class InterviewSession
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid ApplicationId { get; set; }

        [Required]
        public DateTime StartedAt { get; set; } = DateTime.UtcNow;

        public DateTime? CompletedAt { get; set; }

        [StringLength(5000, ErrorMessage = "Feedback can be up to 5000 characters")]
        public string? FinalFeedback { get; set; }

        // --- Navigation Properties ---

        [ForeignKey(nameof(ApplicationId))]
        public virtual Application? Application { get; set; }

        // One-to-Many: One session has many AI-generated questions
        public virtual ICollection<InterviewQuestion> Questions { get; set; } = new HashSet<InterviewQuestion>();
    }

}
