using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using JobBoard.Infrastructure.DTO.RagAIInterview;
using JobBoard.Infrastructure.Repository.IServicesRepository;
using Microsoft.Extensions.Logging;

namespace JobBoard.Infrastructure.Repository.Implementation
{
    public class InterviewAiClient : IInterviewAiClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<InterviewAiClient> _logger;

        public InterviewAiClient(HttpClient httpClient, ILogger<InterviewAiClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<List<AIQuestionResponseDTO>> GetQuestionsFromAiAsync(
            Guid projectId,
            Stream fileStream,
            string fileName,
            string jobTitle,
            string jobDescription)
        {
            using var content = new MultipartFormDataContent();

            var fileContent = new StreamContent(fileStream);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");

            content.Add(fileContent, "file", fileName);
            content.Add(new StringContent(jobTitle ?? string.Empty), "job_title");
            content.Add(new StringContent(jobDescription ?? string.Empty), "job_description");

            var response = await _httpClient.PostAsync($"/api/v1/interview/start/{projectId}", content);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError("FastAPI Start Error for project {ProjectId}: {Error}", projectId, error);
                throw new Exception("AI service is currently unavailable.");
            }

            try
            {
                var jsonElement = await response.Content.ReadFromJsonAsync<JsonElement>();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                if (jsonElement.ValueKind == JsonValueKind.Array)
                    return ParseJsonArray(jsonElement, options);

                if (jsonElement.ValueKind == JsonValueKind.Object)
                {
                    if (jsonElement.TryGetProperty("questions", out var questionsProp)
                        && questionsProp.ValueKind == JsonValueKind.Array)
                        return ParseJsonArray(questionsProp, options);
                }

                return new List<AIQuestionResponseDTO>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to parse AI questions response for project {ProjectId}", projectId);
                throw new Exception("AI service is currently unavailable.");
            }
        }

        public async Task<AIEvaluationResponseDTO> EvaluateInterviewAsync(
            Guid projectId,
            List<string> questions,
            List<string> answers)
        {
            var requestBody = new AIEvaluationRequestDTO
            {
                Questions = questions,
                Answers = answers
            };

            var response = await _httpClient.PostAsJsonAsync($"/api/v1/interview/evaluate/{projectId}", requestBody);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError("FastAPI Evaluation Error for project {ProjectId}: {Error}", projectId, error);
                throw new Exception("AI evaluation service is currently unavailable.");
            }

            var evaluationResult = await response.Content.ReadFromJsonAsync<AIEvaluationResponseDTO>();
            return evaluationResult ?? new AIEvaluationResponseDTO();
        }

        private List<AIQuestionResponseDTO> ParseJsonArray(JsonElement arrayElement, JsonSerializerOptions options)
        {
            var list = new List<AIQuestionResponseDTO>();

            foreach (var item in arrayElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    list.Add(new AIQuestionResponseDTO
                    {
                        QuestionText = item.GetString() ?? string.Empty,
                        ExpectedKeyPoints = "AI expectations generated during evaluation"
                    });
                }
                else if (item.ValueKind == JsonValueKind.Object)
                {
                    try
                    {
                        var dto = JsonSerializer.Deserialize<AIQuestionResponseDTO>(item.GetRawText(), options);
                        if (dto != null)
                        {
                            if (string.IsNullOrEmpty(dto.QuestionText))
                            {
                                if (item.TryGetProperty("question", out var qProp))
                                    dto.QuestionText = qProp.GetString() ?? string.Empty;
                                else if (item.TryGetProperty("text", out var tProp))
                                    dto.QuestionText = tProp.GetString() ?? string.Empty;
                            }

                            if (string.IsNullOrEmpty(dto.ExpectedKeyPoints))
                            {
                                if (item.TryGetProperty("expected_key_points", out var ekpProp))
                                    dto.ExpectedKeyPoints = ekpProp.GetString() ?? string.Empty;
                            }

                            list.Add(dto);
                        }
                    }
                    catch
                    {
                        continue;
                    }
                }
            }

            return list;
        }
    }

}
