using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.AiInterviewDTOS
{
    public class SubmitAnswerDto
    {
        public Guid QuestionId { get; set; }
        public string ResponseText { get; set; } = string.Empty;
    }
}
