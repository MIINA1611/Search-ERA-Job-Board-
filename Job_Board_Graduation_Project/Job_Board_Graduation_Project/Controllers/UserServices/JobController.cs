using System.Security.Claims;
using Job_Board_Graduation_Project.Hubs;
using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.JobDTOS;
using JobBoard.Infrastructure.MappingHelper;
using JobBoard.Infrastructure.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using static JobBoard.Domain.Model.Helper;

namespace Job_Board_Graduation_Project.Controllers.UserServices
{
    [Route("api/[controller]")]
    [ApiController]
    public class JobController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHubContext<JobRT> _hubContext;
        private readonly JobMapper _jobMapper;
        private readonly ILogger<JobController> _logger;
        public JobController(IUnitOfWork unitOfWork, IHubContext<JobRT> hubContext, JobMapper jobMapper, ILogger<JobController> logger)
        {
            _unitOfWork = unitOfWork;
            _hubContext = hubContext;
            _jobMapper = jobMapper;
            _logger = logger;
        }
        [HttpGet("GetAllCompanyForEmployer")]
        [Authorize(Roles = Helper.EmployerRole)]
        public async Task<IActionResult> GetAllCompanyForEmployer()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var companies = await _unitOfWork.Company.GetAll(c => c.EmployerId == userId);
            if(companies == null || !companies.Any())
                return NotFound("No companies found for the current employer.");
            var companyDTOs = companies.Select(c => new
            {
                c.Id,
                c.CompanyName
            }).ToList();
            return Ok(companyDTOs);
        }

        [HttpPost("CreateJob")]
        [Authorize(Roles = Helper.EmployerRole + "," + Helper.AdminRole)]
        public async Task<IActionResult> CreateJob([FromForm] CreateJobDTO Model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var company = await _unitOfWork.Company.GetBy(c => c.EmployerId == userId);

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (Model.Deadline <= DateTime.UtcNow)
                return BadRequest("Deadline must be a future date.");

            var NewJob = new Job
            {
                Id = Guid.NewGuid(),
                PublisherId = userId,
                CompanyId = company?.Id,
                CategoryId = Model.CategoryId,
                Title = Model.Title,
                Description = Model.Description,
                Location = Model.Location,
                SalaryRange = Model.SalaryRange,
                JobType = Model.JobType,
                Summary = Model.Summary,
                CreatedAt = DateTime.UtcNow,
                Deadline = Model.Deadline,
                Status = (int)Helper.JobStatus.Pending
            };

            await _unitOfWork.Job.AddAsync(NewJob);

            // ربط المهارات بطريقة آمنة مع التحقق من وجودها في جدول المهارات الأساسي أولاً
            if (Model.SkillIds != null && Model.SkillIds.Any())
            {
                foreach (var skillId in Model.SkillIds)
                {
                    // التحقق من وجود المهارة في قاعدة البيانات قبل الإضافة لجدول الربط
                    var skillExists = await _unitOfWork.Skill.GetBy(s => s.Id == skillId);

                    if (skillExists != null)
                    {
                        await _unitOfWork.JobSkill.AddAsync(new JobSkill
                        {
                            JobId = NewJob.Id,
                            SkillId = skillId
                        });
                    }
                }
            }

            await _unitOfWork.CompleteAsync();

            NewJob.Company = company;

            var baseUrl = $"{Request.Scheme}://{Request.Host}";

            var jobToPush = _jobMapper.GetJobs(NewJob, baseUrl);

            await _hubContext.Clients.All.SendAsync("ReceiveNewJob", jobToPush);

            return Ok("A new job has been created successfully.");
        }

        [HttpGet("SearchSkills")]
        public async Task<IActionResult> SearchSkills(string term)
        {
            if (string.IsNullOrWhiteSpace(term)) return Ok(new List<string>());

            // بنجيب المهارات اللي اسمها بيحتوي على الكلمة اللي اليوزر كتبها
            var skills = await _unitOfWork.Skill.GetAll(s => s.SkillName.Contains(term));

            // بنرجع بس الـ Id والـ Name عشان الـ Frontend يعرضهم
            return Ok(skills.Select(s => new { s.Id, s.SkillName }));
        }
        [HttpGet("GetAllJobs")]
        public async Task<IActionResult> GetAllJobs()
        {
            var jobs = await _unitOfWork.Job.GetAll(x=>x.Status == (int)Helper.JobStatus.Open, wordInclude: "Company");
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var JobDTO = jobs.Select(p => _jobMapper.GetJobs(p,baseUrl)).ToList();
            return Ok(JobDTO);
        }

        [HttpGet("GetJobDetails/{Id}")]
        public async Task<IActionResult> GetJobDetails(Guid Id)
        {
          var job = await _unitOfWork.Job.GetBy(j => j.Id == Id && j.Status == (int)Helper.JobStatus.Open, wordInclude: "Company");
            if (job == null)
                return NotFound("Job not found.");
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var jobDetailDTO = await _jobMapper.GetDetailsJob(job,baseUrl);
            return Ok(jobDetailDTO);
        }
        [HttpGet("GetRecommindations")]
        public async Task<IActionResult> GetRecommindations()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { Message = "Unauthorized access." });

            var profile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);
            if (profile == null)
                return BadRequest(new { Message = "User profile not found." });

            var resume = await _unitOfWork.Resume.GetBy(r => r.ProfileId == profile.Id);
            if (resume == null || string.IsNullOrEmpty(resume.FileUrl))
                return BadRequest(new { Message = "Please upload your CV first to get recommendations." });

            try
            {
                var profileSkills = await _unitOfWork.ProfileSkill.GetAll(x => x.ProfileId == profile.Id);

                if (profileSkills == null || !profileSkills.Any())
                    return BadRequest(new { Message = "No skills found in your profile. Please upload your CV first." });

                var skillIds = profileSkills.Select(ps => ps.SkillId).ToList();

                var matchingJobSkills = await _unitOfWork.JobSkill.GetAll(
                    x => skillIds.Contains(x.SkillId),
                    wordInclude: "Job,Job.Company,Job.Category"
                );

                if (matchingJobSkills == null || !matchingJobSkills.Any())
                    return Ok(new { Message = "No recommendations found based on your skills.", Data = new List<object>() });

                var baseUrl = $"{Request.Scheme}://{Request.Host}";

                var recommendedJobs = matchingJobSkills
                    .GroupBy(x => x.JobId)
                    .Select(g => new
                    {
                        Job = g.First().Job,
                        MatchedSkillsCount = g.Count()
                    })
                    .Where(x => x.Job != null && x.Job.Status == (int)Helper.JobStatus.Open)
                    .OrderByDescending(x => x.MatchedSkillsCount)
                    .Take(10)
                    .Select(x => new
                    {
                        JobId = x.Job.Id,
                        Title = x.Job.Title,
                        CompanyName = x.Job.Company?.CompanyName ?? "Unknown",
                        Location = x.Job.Location,
                        SalaryRange = x.Job.SalaryRange,
                        Category = x.Job.Category?.CategoryName ?? "Unknown",
                        MatchedSkillsCount = x.MatchedSkillsCount,
                        CreatedAt = x.Job.CreatedAt,
                        LogoCompanyURL = x.Job.Company != null && !string.IsNullOrEmpty(x.Job.Company.LogoUrl)
                            ? $"{baseUrl}{x.Job.Company.LogoUrl}"
                            : null,
                        CompanyRating = x.Job.Company != null ? x.Job.Company.AverageRating : 0
                    })
                    .ToList();

                return Ok(new
                {
                    Message = "Recommendations generated successfully.",
                    TotalMatches = recommendedJobs.Count,
                    Data = recommendedJobs
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetRecommendations failed for user: {UserId}", userId);
                return StatusCode(500, new { Message = "Failed to generate recommendations. Please try again." });
            }
        }
    }
}
