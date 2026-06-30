using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.RagAIInterview
{
    public class AIEvaluationRequestDTO
    {
        [JsonPropertyName("questions")]
        public List<string> Questions { get; set; } = new();

        [JsonPropertyName("answers")]
        public List<string> Answers { get; set; } = new();
    }
}
