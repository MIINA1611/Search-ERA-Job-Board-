using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class InterviewQuestion
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid SessionId { get; set; }


        [Required(ErrorMessage = "Question text cannot be empty")]
        [StringLength(2000)]
        public string QuestionText { get; set; } = string.Empty;

        [Required(ErrorMessage = "AI expectations are required for scoring")]
        public string ExpectedKeyPoints { get; set; } = string.Empty;
        public DateTime? AskedAt { get; set; }

        // Navigation Properties
        [ForeignKey(nameof(SessionId))]
        public virtual InterviewSession? Session { get; set; }

        public virtual InterviewResponse? Response { get; set; }
    }
}
