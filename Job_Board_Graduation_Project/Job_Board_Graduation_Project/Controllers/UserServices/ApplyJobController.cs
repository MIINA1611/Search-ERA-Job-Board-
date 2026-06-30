using System.Security.Claims;
using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.AiInterviewDTOS;
using JobBoard.Infrastructure.DTO.ApplicationsDTOS;
using JobBoard.Infrastructure.DTO.RagAIInterview;
using JobBoard.Infrastructure.Repository;
using JobBoard.Infrastructure.Repository.Implementation;
using JobBoard.Infrastructure.Repository.IServicesRepository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static JobBoard.Domain.Model.Helper;

namespace Job_Board_Graduation_Project.Controllers.UserServices
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = Helper.JobSeekerRole)]
    public class ApplyJobController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IGeminiService _resumeMatcher;
        private readonly IInterviewAiClient _aiClient;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<ApplyJobController> _logger;


        public ApplyJobController(IUnitOfWork unitOfWork, IWebHostEnvironment webHostEnvironment, IInterviewAiClient aiClient, IGeminiService resumeMatcher, ILogger<ApplyJobController> logger)
        {
            _unitOfWork = unitOfWork;
            _webHostEnvironment = webHostEnvironment;
            _aiClient = aiClient;
            _resumeMatcher = resumeMatcher;
            _logger = logger;
        }
        /// <summary>
        /// Apply for a job, instantly calculate CV Match Score using Gemini, and save the initial score.
        /// </summary>
        [HttpPost("ApplyJob/{jobId:guid}")]
        public async Task<IActionResult> ApplyJob(Guid jobId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var UserType = await _unitOfWork.ApplicationUser
                .GetBy(x => x.Id == userId && x.UserType == "JobSeeker");
            if (UserType == null)
                return BadRequest("Only Job Seekers can apply for jobs.");

            var existingJob = await _unitOfWork.Job.GetBy(j => j.Id == jobId);
            if (existingJob == null)
                return NotFound("This job does not exist.");

            var profile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);
            if (profile == null)
                return BadRequest("Profile not found. Please complete your profile first.");

            var resume = await _unitOfWork.Resume.GetBy(r => r.ProfileId == profile.Id);
            if (resume == null || string.IsNullOrEmpty(resume.FileUrl))
                return BadRequest("Please upload your CV first before applying.");

            var fileName = Path.GetFileName(resume.FileUrl);
            var physicalPath = Path.Combine(_webHostEnvironment.WebRootPath, "CVOfUsers", fileName);
            if (!System.IO.File.Exists(physicalPath))
                return NotFound("CV file was not found on the server storage. Please re-upload your CV.");

            var existingApplication = await _unitOfWork.Application
                .GetBy(a => a.ProfileId == profile.Id && a.JobId == jobId);
            if (existingApplication != null)
                return BadRequest("You have already applied to this job.");

            try
            {
                var application = new Application
                {
                    Id = Guid.NewGuid(),
                    ProfileId = profile.Id,
                    JobId = jobId,
                    AppliedAt = DateTime.UtcNow,
                    Status = Helper.PendingApplication
                };
                await _unitOfWork.Application.AddAsync(application);

                double calculatedResumeScore = 0;
                bool aiSucceeded = false;

                try
                {
                    using (var stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read))
                    {
                        var matchResult = await _resumeMatcher.GetResumeMatchScoreAsync(
                            stream,
                            existingJob.Title,
                            existingJob.Description
                        );
                        calculatedResumeScore = matchResult.Score;
                        aiSucceeded = true;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "CV match score failed for user: {UserId}", userId);
                }

                var appScore = new ApplicationScore
                {
                    Id = Guid.NewGuid(),
                    ApplicationId = application.Id,
                    ResumeMatchScore = calculatedResumeScore,
                    InterviewScore = 0,
                    OverallScore = calculatedResumeScore / 2.0
                };
                await _unitOfWork.ApplicationScore.AddAsync(appScore);

                await _unitOfWork.CompleteAsync();

                return Ok(new
                {
                    Message = aiSucceeded
                        ? "Application submitted and CV analyzed successfully."
                        : "Application submitted successfully. CV analysis will be available shortly.",
                    ApplicationId = application.Id
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ApplyJob failed for user: {UserId}", userId);
                return StatusCode(500, new { Message = "An error occurred while submitting your application." });
            }
        }

        [HttpPost("Start/{applicationId:guid}")]
        public async Task<IActionResult> StartInterview(Guid applicationId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var profile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);
            if (profile == null)
                return BadRequest(new { Message = "User profile not found." });

            var resume = await _unitOfWork.Resume.GetBy(r => r.ProfileId == profile.Id);
            if (resume == null || string.IsNullOrEmpty(resume.FileUrl))
                return BadRequest(new { Message = "Please upload your CV first." });

            var existingSession = await _unitOfWork.InterviewSession
                .GetBy(s => s.ApplicationId == applicationId);

            if (existingSession != null)
            {
                if (existingSession.CompletedAt != null)
                    return BadRequest(new { Message = "This interview has already been completed." });

                var totalElapsed = DateTime.UtcNow - existingSession.StartedAt;
                if (totalElapsed.TotalMinutes > 30.0)
                {
                    existingSession.CompletedAt = DateTime.UtcNow;
                    _unitOfWork.InterviewSession.Update(existingSession);

                    var appScore = await _unitOfWork.ApplicationScore
                        .GetBy(s => s.ApplicationId == applicationId);
                    if (appScore != null)
                    {
                        appScore.InterviewScore = 0;
                        appScore.OverallScore = appScore.ResumeMatchScore / 2.0;
                        _unitOfWork.ApplicationScore.Update(appScore);
                    }

                    await _unitOfWork.CompleteAsync();
                    return BadRequest(new { Message = "The interview session has expired." });
                }

                return Ok(new
                {
                    SessionId = existingSession.Id,
                    Message = "Resuming your active interview session."
                });
            }

            var application = await _unitOfWork.Application
                .GetBy(a => a.Id == applicationId, wordInclude: "Job");
            if (application == null)
                return NotFound(new { Message = "Application not found." });

            if (application.Job == null)
                return BadRequest(new { Message = "Job details linked to this application were not found." });

            var fileName = Path.GetFileName(resume.FileUrl);
            var physicalPath = Path.Combine(_webHostEnvironment.WebRootPath, "CVOfUsers", fileName);
            if (!System.IO.File.Exists(physicalPath))
                return NotFound(new { Message = "CV file not found on server storage." });

            List<AIQuestionResponseDTO> aiQuestions;
            try
            {
                using (var stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read))
                {
                    aiQuestions = await _aiClient.GetQuestionsFromAiAsync(
                        applicationId,
                        stream,
                        fileName,
                        application.Job.Title,
                        application.Job.Description
                    );
                }

                if (aiQuestions == null || !aiQuestions.Any())
                    return StatusCode(500, new { Message = "Failed to generate questions from AI microservice." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FastAPI question generation failed for application: {ApplicationId}", applicationId);
                return StatusCode(500, new { Message = "Failed to connect to AI microservice." });
            }

            try
            {
                var session = new InterviewSession
                {
                    Id = Guid.NewGuid(),
                    ApplicationId = applicationId,
                    StartedAt = DateTime.UtcNow
                };
                await _unitOfWork.InterviewSession.AddAsync(session);

                foreach (var q in aiQuestions)
                {
                    await _unitOfWork.InterviewQuestion.AddAsync(new InterviewQuestion
                    {
                        Id = Guid.NewGuid(),
                        SessionId = session.Id,
                        QuestionText = q.QuestionText,
                        ExpectedKeyPoints = q.ExpectedKeyPoints,
                        AskedAt = null
                    });
                }

                await _unitOfWork.CompleteAsync();

                return Ok(new
                {
                    SessionId = session.Id,
                    Message = "Interview session started. Questions generated successfully."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "StartInterview DB save failed for application: {ApplicationId}", applicationId);
                return StatusCode(500, new { Message = "An error occurred while starting the interview." });
            }
        }

        /// <summary>
        /// Fetch the next unanswered question and stamp AskedAt to start the 5-minute timer.
        /// </summary>
        [HttpGet("NextQuestion/{sessionId:guid}")]
        public async Task<IActionResult> GetNextQuestion(Guid sessionId)
        {
            var session = await _unitOfWork.InterviewSession.GetBy(s => s.Id == sessionId);
            if (session == null)
                return NotFound(new { Message = "Interview session not found." });

            var questions = await _unitOfWork.InterviewQuestion.GetAll(
                q => q.SessionId == sessionId,
                wordInclude: "Response"
            );

            if (questions == null || !questions.Any())
                return NotFound(new { Message = "No questions found for this session." });

            var nextQuestion = questions.FirstOrDefault(q => q.Response == null);

            if (nextQuestion == null)
            {
                if (session.CompletedAt == null)
                {
                    session.CompletedAt = DateTime.UtcNow;
                    _unitOfWork.InterviewSession.Update(session);
                    await _unitOfWork.CompleteAsync();
                }

                return Ok(new
                {
                    IsFinished = true,
                    Message = "Interview completed!"
                });
            }

            if (nextQuestion.AskedAt == null)
            {
                nextQuestion.AskedAt = DateTime.UtcNow;
                _unitOfWork.InterviewQuestion.Update(nextQuestion);
                await _unitOfWork.CompleteAsync();
            }

            return Ok(new
            {
                IsFinished = false,
                QuestionId = nextQuestion.Id,
                QuestionText = nextQuestion.QuestionText
            });
        }

        /// <summary>
        /// Submit candidate answer, check for 5-minute timeout, and trigger evaluation at the 5th question.
        /// </summary>
        [HttpPost("SubmitAnswer")]
        public async Task<IActionResult> SubmitAnswer([FromBody] SubmitAnswerDto request)
        {
            if (request == null || string.IsNullOrEmpty(request.ResponseText))
                return BadRequest(new { Message = "Answer text is required." });

            var question = await _unitOfWork.InterviewQuestion.GetBy(q => q.Id == request.QuestionId);
            if (question == null)
                return NotFound(new { Message = "Question not found." });

            var existingResponse = await _unitOfWork.InterviewResponse
                .GetBy(r => r.QuestionId == request.QuestionId);
            if (existingResponse != null)
                return BadRequest(new { Message = "This question has already been answered." });

            try
            {
                bool isTimeout = false;
                string finalAnswerText = request.ResponseText;

                if (question.AskedAt.HasValue)
                {
                    var elapsed = DateTime.UtcNow - question.AskedAt.Value;
                    if (elapsed.TotalMinutes > 5.0)
                    {
                        isTimeout = true;
                        finalAnswerText = "The maximum allowed time for answering, which is 5 minutes, has been exceeded.";
                    }
                }

                var userResponse = new InterviewResponse
                {
                    Id = Guid.NewGuid(),
                    QuestionId = request.QuestionId,
                    ResponseText = finalAnswerText,
                    AICritique = isTimeout
                        ? "The grade for this question was cancelled because the allotted time was exceeded."
                        : "Pending final evaluation...",
                    ConfidenceScore = 0
                };
                await _unitOfWork.InterviewResponse.AddAsync(userResponse);
                await _unitOfWork.CompleteAsync();

                var session = await _unitOfWork.InterviewSession
                    .GetBy(s => s.Id == question.SessionId);

                var allQuestions = await _unitOfWork.InterviewQuestion.GetAll(
                    q => q.SessionId == session.Id,
                    wordInclude: "Response"
                );

                var answeredQuestions = allQuestions
                    .Where(q => q.Response != null)
                    .OrderBy(q => q.Id)
                    .ToList();

                if (answeredQuestions.Count == 5)
                {
                    try
                    {
                        await EvaluateAndSaveScoresAsync(session, answeredQuestions);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Evaluation failed for session: {SessionId}", session.Id);
                        return StatusCode(500, new { Message = "Interview completed but evaluation failed. Please contact support." });
                    }

                    return Ok(new
                    {
                        Message = isTimeout
                            ? "A blank answer was recorded because the time limit was exceeded. Interview completed."
                            : "Interview completed and evaluated successfully."
                    });
                }

                return Ok(new
                {
                    Message = isTimeout
                        ? "The time limit of 5 minutes had passed. A blank answer was recorded."
                        : "Answer submitted successfully."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SubmitAnswer failed for question: {QuestionId}", request.QuestionId);
                return StatusCode(500, new { Message = $"Processing failed: {ex.Message}" });
            }
        }

        /// <summary>
        /// Helper method to evaluate the five answers using FastAPI and update score tables.
        /// </summary>
        private async Task EvaluateAndSaveScoresAsync(
            InterviewSession session,
            List<InterviewQuestion> answeredQuestions)
        {
            var questionTexts = answeredQuestions.Select(q => q.QuestionText).ToList();
            var answerTexts = answeredQuestions.Select(q => q.Response.ResponseText).ToList();

            var evaluationResult = await _aiClient
                .EvaluateInterviewAsync(session.ApplicationId, questionTexts, answerTexts);

            for (int i = 0; i < answeredQuestions.Count; i++)
            {
                var currentQ = answeredQuestions[i];

                if (currentQ.Response.ResponseText.StartsWith(
                    "The maximum allowed time for answering"))
                {
                    currentQ.Response.ConfidenceScore = 0;
                    currentQ.Response.AICritique = "Grade cancelled due to exceeding the 5-minute time limit.";
                }
                else if (evaluationResult?.Evaluation?.PerQuestionFeedback != null
                         && evaluationResult.Evaluation.PerQuestionFeedback.Count > i)
                {
                    var eval = evaluationResult.Evaluation.PerQuestionFeedback[i];
                    currentQ.Response.ConfidenceScore = eval.Score * 10;
                    currentQ.Response.AICritique = eval.Feedback;
                }

                _unitOfWork.InterviewResponse.Update(currentQ.Response);
            }

            double totalInterviewScore = answeredQuestions.Sum(q => q.Response.ConfidenceScore);
            double averageInterviewScore = totalInterviewScore / 5.0;

            var appScore = await _unitOfWork.ApplicationScore
                .GetBy(s => s.ApplicationId == session.ApplicationId);

            if (appScore == null)
            {
                appScore = new ApplicationScore
                {
                    Id = Guid.NewGuid(),
                    ApplicationId = session.ApplicationId,
                    ResumeMatchScore = 0,
                    InterviewScore = averageInterviewScore,
                    OverallScore = averageInterviewScore
                };
                await _unitOfWork.ApplicationScore.AddAsync(appScore);
            }
            else
            {
                appScore.InterviewScore = averageInterviewScore;
                appScore.OverallScore = (appScore.ResumeMatchScore + averageInterviewScore) / 2.0;
                _unitOfWork.ApplicationScore.Update(appScore);
            }

            session.CompletedAt = DateTime.UtcNow;
            _unitOfWork.InterviewSession.Update(session);

            await _unitOfWork.CompleteAsync();
        }

        /// <summary>
        /// Abort the interview session instantly and zero out scores due to violations.
        /// </summary>
        [HttpPost("Abort/{sessionId:guid}")]
        public async Task<IActionResult> AbortInterview(Guid sessionId)
        {
            var session = await _unitOfWork.InterviewSession.GetBy(s => s.Id == sessionId);
            if (session == null)
                return NotFound(new { Message = "Session not found." });

            if (session.CompletedAt != null)
                return BadRequest(new { Message = "This session is already completed." });

            session.CompletedAt = DateTime.UtcNow;
            _unitOfWork.InterviewSession.Update(session);

            var appScore = await _unitOfWork.ApplicationScore
                .GetBy(s => s.ApplicationId == session.ApplicationId);

            if (appScore == null)
            {
                appScore = new ApplicationScore
                {
                    Id = Guid.NewGuid(),
                    ApplicationId = session.ApplicationId,
                    ResumeMatchScore = 0,
                    InterviewScore = 0,
                    OverallScore = 0
                };
                await _unitOfWork.ApplicationScore.AddAsync(appScore);
            }
            else
            {
                appScore.InterviewScore = 0;
                appScore.OverallScore = appScore.ResumeMatchScore / 2.0;
                _unitOfWork.ApplicationScore.Update(appScore);
            }

            await _unitOfWork.CompleteAsync();

            return Ok(new { Message = "The interview has been aborted and marked as failed due to violation." });
        }

        /// <summary>
        /// Fetch all applications for the current authenticated job seeker.
        /// </summary>
        [HttpGet("AllApplications")]
        public async Task<IActionResult> AllApplications()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return BadRequest("User ID not found in token.");

            var profile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);
            if (profile == null)
                return BadRequest("Profile not found for the user.");

            var applications = await _unitOfWork.Application.GetAll(
                a => a.ProfileId == profile.Id,
                wordInclude: "Job,Job.Company,ApplicationScores,InterviewSessions"
            );

            var result = applications.Select(x => new AllApplicationDTO
            {
                ApplicationId = x.Id,
                JobTitle = x.Job?.Title ?? "Unknown",
                CompanyName = x.Job?.Company?.CompanyName ?? "Unknown",
                AppliedAt = x.AppliedAt,
                Status = x.Status,
                RejectionReason = x.RejectionReason ?? "No reason provided",
                CompletedAt = x.InterviewSessions?.FirstOrDefault()?.CompletedAt,
                ResumeMatchScore = x.ApplicationScores?.FirstOrDefault()?.ResumeMatchScore ?? 0,
                InterviewScore = x.ApplicationScores?.FirstOrDefault()?.InterviewScore ?? 0,
                OverallScore = x.ApplicationScores?.FirstOrDefault()?.OverallScore ?? 0,
                JobId = x.JobId
            }).ToList();

            return Ok(result);
        }

        /// <summary>
        /// Get instant AI insights and match score between user CV and Job Description.
        /// </summary>
        [HttpPost("GetInsight/{jobId:guid}")]
        public async Task<IActionResult> GetInsight(Guid jobId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { Message = "Unauthorized access." });

            var profile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);
            if (profile == null)
                return BadRequest(new { Message = "User profile not found." });

            var resume = await _unitOfWork.Resume.GetBy(r => r.ProfileId == profile.Id);
            if (resume == null || string.IsNullOrEmpty(resume.FileUrl))
                return BadRequest(new { Message = "Please upload your CV first to get insights." });

            var job = await _unitOfWork.Job.GetBy(j => j.Id == jobId);
            if (job == null)
                return NotFound(new { Message = "Job not found." });

            var fileName = Path.GetFileName(resume.FileUrl);
            var physicalPath = Path.Combine(_webHostEnvironment.WebRootPath, "CVOfUsers", fileName);
            if (!System.IO.File.Exists(physicalPath))
                return NotFound(new { Message = "CV file not found on the server storage." });

            try
            {
                using (var stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read))
                {
                    var insightResult = await _resumeMatcher.GetResumeMatchScoreAsync(
                        stream,
                        job.Title,
                        job.Description
                    );

                    return Ok(new
                    {
                        Score = insightResult.Score,
                        Explanation = insightResult.Explanation
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetInsight failed for user: {UserId}", userId);
                return StatusCode(500, new { Message = "Insight generation failed. Please try again." });
            }
        }
    }
}

    //==============================================================================
    //[HttpPost("StartInterview/{applicationId:guid}")]
    //public async Task<IActionResult> StartInterview(Guid applicationId)
    //{
    //    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
    //    var profile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);

    //    if (profile == null)
    //        return BadRequest(new { Message = "User profile not found." });

    //    var resume = await _unitOfWork.Resume.GetBy(r => r.ProfileId == profile.Id);
    //    if (resume == null || string.IsNullOrEmpty(resume.RawText))
    //        return BadRequest(new { Message = "No extracted resume text found. Please upload and parse your CV first." });

    //    var session = new InterviewSession
    //    {
    //        Id = Guid.NewGuid(),
    //        ApplicationId = applicationId,
    //        StartedAt = DateTime.UtcNow
    //    };
    //    await _unitOfWork.InterviewSession.AddAsync(session);

    //    try
    //    {
    //        var aiQuestions = await _geminiService.GenerateInterviewQuestionsAsync(resume.RawText);

    //        if (aiQuestions == null || !aiQuestions.Any())
    //            return StatusCode(500, new { Message = "Failed to generate interview questions from AI." });

    //        foreach (var q in aiQuestions)
    //        {
    //            await _unitOfWork.InterviewQuestion.AddAsync(new InterviewQuestion
    //            {
    //                Id = Guid.NewGuid(),
    //                SessionId = session.Id,
    //                QuestionText = q.QuestionText,
    //                ExpectedKeyPoints = q.ExpectedKeyPoints
    //            });
    //        }

    //        await _unitOfWork.CompleteAsync();

    //        return Ok(new
    //        {
    //            SessionId = session.Id,
    //            Message = "Interview session started and questions generated successfully using internal Gemini Service."
    //        });
    //    }
    //    catch (Exception ex)
    //    {
    //        return StatusCode(500, new { Message = $"Integration Failed: {ex.Message}" });
    //    }
    //}
    //[HttpGet("GetNextQuestion/{sessionId:guid}")]
    //public async Task<IActionResult> GetNextQuestion(Guid sessionId)
    //{
    //    // 1. التحقق من وجود الجلسة
    //    var session = await _unitOfWork.InterviewSession.GetBy(s => s.Id == sessionId);
    //    if (session == null)
    //        return NotFound(new { Message = "Interview session not found" });

    //    // 2. جلب الأسئلة المرتبطة بهذه الجلسة متضمنة الإجابات الخاصة بها لمعرفة حالتها
    //    var questions = await _unitOfWork.InterviewQuestion.GetAll(
    //        q => q.SessionId == sessionId,
    //        wordInclude: "Response"
    //    );

    //    if (questions == null || !questions.Any())
    //        return NotFound(new { Message = "No questions found for this session" });

    //    // 3. فلترة أول سؤال لا يمتلك إجابة مسجلة في جدول الـ Response
    //    var nextQuestion = questions.FirstOrDefault(q => q.Response == null);

    //    // 4. إذا تمت الإجابة على كل الأسئلة الخمسة، نبلغ الفرونت آند بانتهاء الجلسة
    //    if (nextQuestion == null)
    //    {
    //        return Ok(new
    //        {
    //            IsFinished = true,
    //            Message = "Interview completed successfully"
    //        });
    //    }

    //    // 5. إرجاع السؤال الحالي لعرضه على الشاشة
    //    return Ok(new
    //    {
    //        IsFinished = false,
    //        QuestionId = nextQuestion.Id,
    //        QuestionText = nextQuestion.QuestionText
    //    });
    //}
    //[HttpPost("SubmitAnswer")]
    //public async Task<IActionResult> SubmitAnswer([FromBody] SubmitAnswerDto request)
    //{
    //    if (request == null || string.IsNullOrEmpty(request.ResponseText))
    //        return BadRequest(new { Message = "Answer text is required" });

    //    var question = await _unitOfWork.InterviewQuestion.GetBy(q => q.Id == request.QuestionId);
    //    if (question == null)
    //        return NotFound(new { Message = "Question not found" });

    //    var existingResponse = await _unitOfWork.InterviewResponse.GetBy(r => r.QuestionId == request.QuestionId);
    //    if (existingResponse != null)
    //        return BadRequest(new { Message = "This question has already been answered" });

    //    try
    //    {
    //        // 1. تقييم الإجابة عبر Gemini
    //        var evaluation = await _geminiService.EvaluateAnswerAsync(
    //            question.QuestionText,
    //            question.ExpectedKeyPoints,
    //            request.ResponseText
    //        );

    //        double finalScore = evaluation.Score * 10; // تحويل لنطاق من 100

    //        // 2. حفظ الإجابة الحالية
    //        var userResponse = new InterviewResponse
    //        {
    //            Id = Guid.NewGuid(),
    //            QuestionId = request.QuestionId,
    //            ResponseText = request.ResponseText,
    //            AICritique = evaluation.Feedback,
    //            ConfidenceScore = finalScore
    //        };
    //        await _unitOfWork.InterviewResponse.AddAsync(userResponse);

    //        // 3. التحقق من اكتمال المقابلة لتحديث جدول الـ ApplicationScore
    //        var session = await _unitOfWork.InterviewSession.GetBy(s => s.Id == question.SessionId);
    //        var allQuestions = await _unitOfWork.InterviewQuestion.GetAll(
    //            q => q.SessionId == session.Id,
    //            wordInclude: "Response"
    //        );

    //        // حساب عدد الأسئلة التي تمت الإجابة عليها (بما فيها السؤال الحالي)
    //        var answeredCount = allQuestions.Count(q => q.Response != null) + 1;

    //        if (answeredCount == 5)
    //        {
    //            // حساب متوسط درجات المقابلة بالكامل
    //            double totalInterviewScore = allQuestions
    //                .Where(q => q.Response != null)
    //                .Sum(q => q.Response.ConfidenceScore) + finalScore;

    //            double averageInterviewScore = totalInterviewScore / 5;

    //            // جلب سجل الـ ApplicationScore الحالي أو إنشاء سجل جديد
    //            var appScore = await _unitOfWork.ApplicationScore.GetBy(s => s.ApplicationId == session.ApplicationId);

    //            if (appScore == null)
    //            {
    //                appScore = new ApplicationScore
    //                {
    //                    Id = Guid.NewGuid(),
    //                    ApplicationId = session.ApplicationId,
    //                    ResumeMatchScore = 0, // يتم تحديثه عند فحص الـ CV بالـ ATS
    //                    InterviewScore = averageInterviewScore,
    //                    OverallScore = averageInterviewScore // الدرجة الكلية الافتراضية
    //                };
    //                await _unitOfWork.ApplicationScore.AddAsync(appScore);
    //            }
    //            else
    //            {
    //                appScore.InterviewScore = averageInterviewScore;
    //                // الدرجة الكلية هي متوسط تطابق الـ CV مع تقييم الإنترفيو
    //                appScore.OverallScore = (appScore.ResumeMatchScore + averageInterviewScore) / 2;
    //                _unitOfWork.ApplicationScore.Update(appScore);
    //            }
    //        }

    //        await _unitOfWork.CompleteAsync();

    //        return Ok(new
    //        {
    //            Message = "Answer submitted and scores updated successfully",
    //            Score = finalScore,
    //            Feedback = evaluation.Feedback
    //        });
    //    }
    //    catch (Exception ex)
    //    {
    //        return StatusCode(500, new { Message = $"Processing failed: {ex.Message}" });
    //    }
    //}

    //[HttpGet("GetInterviewReport/{sessionId:guid}")]
    //public async Task<IActionResult> GetInterviewReport(Guid sessionId)
    //{
    //    var session = await _unitOfWork.InterviewSession.GetBy(s => s.Id == sessionId);
    //    if (session == null)
    //        return NotFound(new { Message = "Interview session not found" });

    //    var questions = await _unitOfWork.InterviewQuestion.GetAll(
    //        q => q.SessionId == sessionId,
    //        wordInclude: "Response"
    //    );

    //    if (questions == null || !questions.Any())
    //        return NotFound(new { Message = "No questions or answers found for this session" });

    //    var answeredQuestions = questions.Where(q => q.Response != null).ToList();
    //    double averageScore = answeredQuestions.Any()
    //        ? answeredQuestions.Average(q => q.Response.ConfidenceScore)
    //        : 0;

    //    return Ok(new
    //    {
    //        SessionId = sessionId,
    //        StartedAt = session.StartedAt,
    //        TotalScore = Math.Round(averageScore, 2),
    //        Details = questions.Select(q => new
    //        {
    //            QuestionText = q.QuestionText,
    //            CandidateAnswer = q.Response?.ResponseText ?? "No Answer provided",
    //            Score = q.Response?.ConfidenceScore ?? 0,
    //            Feedback = q.Response?.AICritique ?? "No feedback available"
    //        })
    //    });
    //}

    //[HttpGet("JobApplicants/{jobId:guid}")]
    //public async Task<IActionResult> GetJobApplicantsWithScores(Guid jobId)
    //{
    //    // جلب طلبات التقديم مع بيانات البروفايل وجدول الدرجات المدمج مباشرة
    //    var applications = await _unitOfWork.Application.GetAll(
    //        a => a.JobId == jobId,
    //        wordInclude: "Profile,ApplicationScore"
    //    );

    //    if (applications == null || !applications.Any())
    //        return NotFound(new { Message = "No applications found for this job" });

    //    // بناء القائمة مباشرة وبسرعة دون استخدام أي حلقات تكرارية معقدة لحساب الدرجات
    //    var result = applications.Select(app => new
    //    {
    //        ApplicationId = app.Id,
    //        CandidateName = app.Profile?.FullName ?? "Unknown",
    //        Email = app.Profile?.Email ?? string.Empty,
    //        AppliedAt = app.CreatedAt,
    //        ResumeScore = app.ApplicationScore?.ResumeMatchScore ?? 0,
    //        InterviewScore = app.ApplicationScore?.InterviewScore ?? 0,
    //        OverallScore = app.ApplicationScore?.OverallScore ?? 0,
    //        HasCompletedInterview = app.ApplicationScore != null && app.ApplicationScore.InterviewScore > 0
    //    })
    //    .OrderByDescending(r => r.OverallScore) // الترتيب التلقائي حسب النتيجة الإجمالية
    //    .ToList();

    //    return Ok(result);
    //}




