using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.AiInterviewDTOS
{
    public class GeminiQuestionDto
    {
        [JsonPropertyName("QuestionText")]
        public string QuestionText { get; set; } = string.Empty;

        [JsonPropertyName("ExpectedKeyPoints")]
        public string ExpectedKeyPoints { get; set; } = string.Empty;
    }
}
