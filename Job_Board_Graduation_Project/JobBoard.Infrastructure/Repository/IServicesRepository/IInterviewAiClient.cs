using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobBoard.Infrastructure.DTO.RagAIInterview;

namespace JobBoard.Infrastructure.Repository.IServicesRepository
{
    public interface IInterviewAiClient
    {
        Task<List<AIQuestionResponseDTO>> GetQuestionsFromAiAsync(Guid projectId, Stream fileStream, string fileName, string jobTitle,
            string jobDescription);
        Task<AIEvaluationResponseDTO> EvaluateInterviewAsync(Guid projectId, List<string> questions, List<string> answers);

    }
}
