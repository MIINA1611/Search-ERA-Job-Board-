using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobBoard.Infrastructure.DTO.AiInterviewDTOS;
using JobBoard.Infrastructure.DTO.ApplicationsDTOS;
using JobBoard.Infrastructure.DTO.CVServicesDTOS;

namespace JobBoard.Infrastructure.Repository.IServicesRepository
{
    public interface IGeminiService
    {
        Task<ResumeDataResponse> ExtractFullResumeDataAsync(string resumeText);
        //Task<List<GeminiQuestionDto>> GenerateInterviewQuestionsAsync(string resumeText);
        //Task<GeminiEvaluationDto> EvaluateAnswerAsync(string questionText, string expectedKeyPoints, string candidateAnswer);
        // 1. واجهة الخدمة لتقييم السيرة الذاتية ومطابقتها مع الوظيفة

        Task<ResumeMatchResultDTO> GetResumeMatchScoreAsync(Stream cvStream, string jobTitle, string jobDescription);

    }
}
