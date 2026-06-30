using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using JobBoard.Infrastructure.DTO.AiInterviewDTOS;
using JobBoard.Infrastructure.DTO.AISolutionsDTOS;
using JobBoard.Infrastructure.DTO.ApplicationsDTOS;
using JobBoard.Infrastructure.DTO.CVServicesDTOS;
using JobBoard.Infrastructure.Repository.IServicesRepository;
using Microsoft.Extensions.Logging;

namespace JobBoard.Infrastructure.Repository.Implementation
{
    public class GeminiService : IGeminiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey = "";
        private readonly ILogger<GeminiService> _logger;

        public GeminiService(HttpClient httpClient, ILogger<GeminiService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<ResumeDataResponse> ExtractFullResumeDataAsync(string resumeText)
        {
            var apiKey = _apiKey.Trim();
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

            var prompt = @"You are a professional ATS resume parser. Extract structured data from the resume text below.
Return ONLY a valid JSON object. NO markdown, NO backticks, NO explanations, NO comments.

The JSON MUST follow this EXACT structure and field names (case-sensitive):

{
  ""Experience"": [
    {
      ""CompanyName"": ""string"",
      ""JobTitle"": ""string"",
      ""Description"": ""string"",
      ""Location"": ""string"",
      ""StartDate"": ""YYYY-MM-DD"",
      ""EndDate"": ""YYYY-MM-DD"",
      ""IsCurrent"": false
    }
  ],
  ""Education"": [
    {
      ""Degree"": ""string"",
      ""FieldOfStudy"": ""string"",
      ""Institution"": ""string"",
      ""StartDate"": ""YYYY-MM-DD"",
      ""EndDate"": ""YYYY-MM-DD"",
      ""Grade"": ""string""
    }
  ],
  ""Projects"": [
    {
      ""Title"": ""string"",
      ""Description"": ""string"",
      ""Link"": ""string"",
      ""ToolsUsed"": ""string""
    }
  ],
  ""Skills"": [""string""]
}

CRITICAL EXTRACTION RULES:

1. **Skills**: 
   - MUST be a flat array of plain strings ONLY. Example: [""C#"", ""SQL Server"", ""JWT"", ""Stripe"", ""Entity Framework""].
   - NEVER use objects, categories, or nested structures like {""name"": ""C#""}.
   - Extract individual technologies/tools/languages as separate string items.
   - Remove duplicates.

2. **Extraction Accuracy**:
   - Extract EXACT values from the resume text. Never invent, assume, or hallucinate data.
   - Job titles, company names, project titles, and institutions must match the resume word-for-word.
   - For Projects: use the original project title as written. NEVER use 'Untitled Project' or generic names.
   - For ToolsUsed in Projects: extract specific technologies mentioned in the project description (e.g., ""Stripe, JWT, SQL Server, Entity Framework"") as a comma-separated string. Do not use 'General Technologies'.

3. **Dates** (VERY IMPORTANT):
   - Always use 'YYYY-MM-DD' format as a string.
   - If only year is mentioned: use 'YYYY-01-01' (e.g., 2022 → '2022-01-01').
   - If only month and year: use 'YYYY-MM-01' (e.g., 'March 2023' → '2023-03-01').
   - If date is completely missing: use '2000-01-01' as a placeholder.
   - For 'Present', 'Current', 'Now', or 'Ongoing' as EndDate: use today's date in 'YYYY-MM-DD' format AND set IsCurrent to true.

4. **IsCurrent** (MUST be boolean true/false, NOT a number, NOT a string):
   - Set to true ONLY if the experience explicitly says 'Present', 'Current', 'Now', 'Ongoing', or has no end date but is clearly the current job.
   - Otherwise, set to false.
   - Valid values: true or false. NEVER use 1, 0, ""true"", or ""false"" as strings.

5. **Description**: 
   - MUST be a single STRING (not an array, not an object).
   - Join multiple bullet points or lines with a single space.
   - Aim for at least 20 characters when content is available. If the resume has minimal info, expand slightly using context from the resume itself.

6. **Empty / Missing Fields**:
   - If a string field is missing in the resume, use an empty string """" (NOT null, NOT 'N/A', NOT 'Unknown').
   - If an entire section (e.g., Projects, Certificates) is missing, return an empty array [].
   - Never omit a key from the JSON structure.

7. **Location**: Extract city and/or country if mentioned (e.g., ""Cairo, Egypt""). Otherwise use empty string """".

8. **Link**: For projects, extract URLs (GitHub repos, live demos, portfolios) if mentioned. Otherwise use empty string """".

9. **Grade**: Extract GPA, percentage, or grade classification if mentioned (e.g., ""3.8/4.0"", ""Excellent"", ""85%""). Otherwise use empty string """".

10. **Output Format**:
    - Return ONLY the raw JSON object.
    - Do NOT wrap in markdown code blocks (no ```json or ```).
    - Do NOT add any text before or after the JSON.
    - Ensure the JSON is valid and parseable.

Resume Text:
" + resumeText;

            var requestObject = new
            {
                contents = new[] { new { parts = new[] { new { text = prompt } } } },
                generationConfig = new
                {
                    responseMimeType = "application/json",
                    temperature = 0.1
                }
            };

            try
            {
                var response = await _httpClient.PostAsJsonAsync(url, requestObject);

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Gemini ExtractResume Error ({StatusCode}): {Error}", response.StatusCode, errorBody);
                    throw new Exception("Gemini service is currently unavailable.");
                }

                var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>();

                string rawJson = jsonResponse.GetProperty("candidates")[0]
                                             .GetProperty("content")
                                             .GetProperty("parts")[0]
                                             .GetProperty("text").GetString();

                rawJson = rawJson.Replace("```json", "").Replace("```", "").Trim();

                _logger.LogInformation("Gemini ExtractResume raw response received successfully.");

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true,
                    ReadCommentHandling = JsonCommentHandling.Skip,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                };

                return JsonSerializer.Deserialize<ResumeDataResponse>(rawJson, options) ?? new ResumeDataResponse();
            }
            catch (JsonException jex)
            {
                _logger.LogError(jex, "Gemini ExtractResume JSON mapping failed.");
                return new ResumeDataResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gemini ExtractResume critical failure.");
                return new ResumeDataResponse();
            }
        }

        public async Task<ResumeMatchResultDTO> GetResumeMatchScoreAsync(Stream cvStream, string jobTitle, string jobDescription)
        {
            var apiKey = _apiKey.Trim();
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

            byte[] pdfBytes;
            using (var memoryStream = new MemoryStream())
            {
                await cvStream.CopyToAsync(memoryStream);
                pdfBytes = memoryStream.ToArray();
            }
            string base64Pdf = Convert.ToBase64String(pdfBytes);

            string systemPrompt = "You are an expert HR applicant tracking system (ATS). Analyze the attached CV (PDF) against the Job Title: '" + jobTitle + "' and the Job Description: '" + jobDescription + "'. Calculate a Match Score from 0 to 100 based on the skills, experience, education, and overall alignment. Provide a structured JSON response matching the requested schema.";

            var requestObject = new
            {
                contents = new[]
                {
                new
                {
                    parts = new object[]
                    {
                        new { text = systemPrompt },
                        new
                        {
                            inlineData = new
                            {
                                mimeType = "application/pdf",
                                data = base64Pdf
                            }
                        }
                    }
                }
            },
                generationConfig = new
                {
                    responseMimeType = "application/json",
                    responseSchema = new
                    {
                        type = "OBJECT",
                        properties = new
                        {
                            score = new { type = "NUMBER", description = "Match score between 0 and 100 based on job fit" },
                            explanation = new { type = "STRING", description = "Brief explanation in English of why this score was assigned" }
                        },
                        required = new[] { "score", "explanation" }
                    },
                    temperature = 0.15
                }
            };

            try
            {
                var response = await _httpClient.PostAsJsonAsync(url, requestObject);

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("Gemini MatchScore Error ({StatusCode}): {Error}", response.StatusCode, errorBody);
                    throw new Exception("Gemini service is currently unavailable.");
                }

                var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>();

                string rawJson = jsonResponse.GetProperty("candidates")[0]
                                             .GetProperty("content")
                                             .GetProperty("parts")[0]
                                             .GetProperty("text").GetString();

                rawJson = rawJson.Replace("```json", "").Replace("```", "").Trim();

                _logger.LogInformation("Gemini MatchScore raw response received successfully.");

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true,
                    ReadCommentHandling = JsonCommentHandling.Skip,
                    NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
                };

                return JsonSerializer.Deserialize<ResumeMatchResultDTO>(rawJson, options)
                       ?? new ResumeMatchResultDTO { Score = 0, Explanation = "Unable to calculate the match score properly." };
            }
            catch (JsonException jex)
            {
                _logger.LogError(jex, "Gemini MatchScore JSON mapping failed.");
                return new ResumeMatchResultDTO { Score = 0, Explanation = "JSON mapping and parsing failed." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gemini MatchScore critical failure.");
                return new ResumeMatchResultDTO { Score = 0, Explanation = "Failed to analyze the CV due to internal server error." };
            }
        }
    }
}

// 2. ميثود توليد أسئلة الإنترفيو
//        public async Task<List<GeminiQuestionDto>> GenerateInterviewQuestionsAsync(string resumeText)
//        {
//            using var client = new HttpClient();
//            var apiKey = _apiKey.Trim();
//            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

//            var prompt = @"You are an expert HR and Technical Interviewer. Analyze the candidate's resume text below and generate exactly 5 relevant, highly customized technical questions based on their skills and experiences.
//For each question, provide the key points (concepts or keywords) that the candidate must mention in their answer to get a full score.

//Return ONLY a valid JSON array of objects. NO markdown, NO backticks, NO explanations, NO comments.

//The JSON MUST follow this EXACT structure and field names (case-sensitive):

//[
//  {
//    ""QuestionText"": ""string"",
//    ""ExpectedKeyPoints"": ""string""
//  }
//]

//CRITICAL RULES:
//1. Generate exactly 5 questions.
//2. Focus on the core technologies, tools, and experiences listed in the resume text.
//3. Ensure 'ExpectedKeyPoints' contains clear, concise technical terms or concepts the interviewer should look for in the user's answer (comma-separated if multiple).
//4. Return ONLY the raw JSON array. Do not wrap in markdown code blocks.

//Resume Text:
//" + resumeText;

//            var requestObject = new
//            {
//                contents = new[] { new { parts = new[] { new { text = prompt } } } },
//                generationConfig = new
//                {
//                    responseMimeType = "application/json",
//                    temperature = 0.3
//                }
//            };

//            try
//            {
//                var response = await client.PostAsJsonAsync(url, requestObject);

//                if (!response.IsSuccessStatusCode)
//                {
//                    var errorBody = await response.Content.ReadAsStringAsync();
//                    throw new Exception($"Gemini Interview Error ({response.StatusCode}): {errorBody}");
//                }

//                var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>();

//                string rawJson = jsonResponse.GetProperty("candidates")[0]
//                                             .GetProperty("content")
//                                             .GetProperty("parts")[0]
//                                             .GetProperty("text").GetString();

//                rawJson = rawJson.Replace("```json", "").Replace("```", "").Trim();

//                Console.WriteLine("=========== GEMINI INTERVIEW RAW JSON ===========");
//                Console.WriteLine(rawJson);
//                Console.WriteLine("=================================================");

//                var options = new JsonSerializerOptions
//                {
//                    PropertyNameCaseInsensitive = true,
//                    AllowTrailingCommas = true,
//                    ReadCommentHandling = JsonCommentHandling.Skip
//                };

//                return JsonSerializer.Deserialize<List<GeminiQuestionDto>>(rawJson, options) ?? new List<GeminiQuestionDto>();
//            }
//            catch (JsonException jex)
//            {
//                Console.WriteLine($"[Interview JSON Mapping Error]: {jex.Message}");
//                return new List<GeminiQuestionDto>();
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"[Interview CRITICAL FAILURE]: {ex.Message}");
//                return new List<GeminiQuestionDto>();
//            }
//        }


//        // 3. الميثود الجديدة لتقييم إجابة المستخدم مقارنة بالنقاط المتوقعة
//        public async Task<GeminiEvaluationDto> EvaluateAnswerAsync(string questionText, string expectedKeyPoints, string candidateAnswer)
//        {
//            using var client = new HttpClient();
//            var apiKey = _apiKey.Trim();
//            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

//            var prompt = @"You are an expert technical interviewer and grader. Grade the candidate's answer based on the question and the expected key points.
//Return ONLY a valid JSON object. NO markdown, NO backticks, NO explanations, NO comments.

//The JSON MUST follow this EXACT structure and field names (case-sensitive):

//{
//  ""Score"": 0,
//  ""Feedback"": ""string""
//}

//CRITICAL GRADING RULES:
//1. **Score**: Must be an integer between 0 and 10 (0 being completely wrong/empty, 10 being perfect coverage of all expected key points).
//2. **Feedback**: Provide a constructive, professional review in professional Arabic. Point out what they answered correctly, what important keywords/concepts they missed from the expected key points, and how they can improve their technical explanation. Keep it concise but valuable (approx 2-4 sentences).
//3. If the candidate's answer is empty, extremely short, or completely irrelevant, assign a Score of 0 and explain that in the feedback politely.

//Question: " + questionText + @"
//Expected Key Points: " + expectedKeyPoints + @"
//Candidate's Answer: " + candidateAnswer;

//            var requestObject = new
//            {
//                contents = new[] { new { parts = new[] { new { text = prompt } } } },
//                generationConfig = new
//                {
//                    responseMimeType = "application/json",
//                    temperature = 0.2
//                }
//            };

//            try
//            {
//                var response = await client.PostAsJsonAsync(url, requestObject);

//                if (!response.IsSuccessStatusCode)
//                {
//                    var errorBody = await response.Content.ReadAsStringAsync();
//                    throw new Exception($"Gemini Evaluation Error ({response.StatusCode}): {errorBody}");
//                }

//                var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>();

//                string rawJson = jsonResponse.GetProperty("candidates")[0]
//                                             .GetProperty("content")
//                                             .GetProperty("parts")[0]
//                                             .GetProperty("text").GetString();

//                rawJson = rawJson.Replace("```json", "").Replace("```", "").Trim();

//                Console.WriteLine("=========== GEMINI EVALUATION RAW JSON ===========");
//                Console.WriteLine(rawJson);
//                Console.WriteLine("==================================================");

//                var options = new JsonSerializerOptions
//                {
//                    PropertyNameCaseInsensitive = true,
//                    AllowTrailingCommas = true,
//                    ReadCommentHandling = JsonCommentHandling.Skip
//                };

//                return JsonSerializer.Deserialize<GeminiEvaluationDto>(rawJson, options) ?? new GeminiEvaluationDto();
//            }
//            catch (JsonException jex)
//            {
//                Console.WriteLine($"[Evaluation JSON Mapping Error]: {jex.Message}");
//                return new GeminiEvaluationDto { Score = 0, Feedback = "حدث خطأ أثناء معالجة تقييم الإجابة." };
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"[Evaluation CRITICAL FAILURE]: {ex.Message}");
//                return new GeminiEvaluationDto { Score = 0, Feedback = "فشل النظام في تقييم الإجابة حالياً." };
//            }
//        }