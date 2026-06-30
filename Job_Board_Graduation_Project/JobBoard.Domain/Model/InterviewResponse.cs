using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class InterviewResponse
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid QuestionId { get; set; }

        [Required(ErrorMessage = "The response text is required for AI analysis")]
        public string ResponseText { get; set; } = string.Empty;

        // ملاحظات الـ AI على الإجابة (ممكن تكون طويلة جداً)
        public string? AICritique { get; set; }

        [Range(0, 100, ErrorMessage = "Confidence score must be between 0 and 100")]
        public double ConfidenceScore { get; set; }

        // --- Navigation Properties ---

        [ForeignKey(nameof(QuestionId))]
        public virtual InterviewQuestion? Question { get; set; }
    }
}
