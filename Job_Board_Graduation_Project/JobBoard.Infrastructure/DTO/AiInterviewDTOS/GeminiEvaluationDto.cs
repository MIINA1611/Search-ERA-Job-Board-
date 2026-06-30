using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.AiInterviewDTOS
{
    public class GeminiEvaluationDto
    {
        [JsonPropertyName("Score")]
        public int Score { get; set; }

        [JsonPropertyName("Feedback")]
        public string Feedback { get; set; } = string.Empty;
    }
}
