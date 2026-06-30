using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.ApplicationsDTOS
{
    public class ResumeMatchResultDTO
    {
        [JsonPropertyName("score")]
        public double Score { get; set; }

        [JsonPropertyName("explanation")]
        public string Explanation { get; set; } = string.Empty;
    }
}
