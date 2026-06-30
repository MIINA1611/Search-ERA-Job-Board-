using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.RagAIInterview
{
    public class EvaluationDetailsDTO
    {
        [JsonPropertyName("final_score")]
        public double FinalScore { get; set; }

        [JsonPropertyName("overall_summary")]
        public string OverallSummary { get; set; } = string.Empty;

        [JsonPropertyName("per_question_feedback")]
        public List<PerQuestionFeedbackDTO> PerQuestionFeedback { get; set; } = new();
    }
}
