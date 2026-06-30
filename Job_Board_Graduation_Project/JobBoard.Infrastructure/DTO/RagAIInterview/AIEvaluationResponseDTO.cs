using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.RagAIInterview
{
    public class AIEvaluationResponseDTO
    {
        [JsonPropertyName("signal")]
        public string Signal { get; set; } = string.Empty;

        [JsonPropertyName("project_id")]
        public Guid ProjectId { get; set; }

        [JsonPropertyName("evaluation")]
        public EvaluationDetailsDTO Evaluation { get; set; } = new();
    }
}
