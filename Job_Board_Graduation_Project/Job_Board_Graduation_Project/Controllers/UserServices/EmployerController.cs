using System.Security.Claims;
using Job_Board_Graduation_Project.Hubs;
using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.ApplicationsDTOS;
using JobBoard.Infrastructure.DTO.CVServicesDTOS;
using JobBoard.Infrastructure.DTO.JobDTOS;
using JobBoard.Infrastructure.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Job_Board_Graduation_Project.Controllers.UserServices
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = Helper.EmployerRole)]
    public class EmployerController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly ILogger<EmployerController> _logger;

        public EmployerController(
            IUnitOfWork unitOfWork,
            IHubContext<NotificationHub> hubContext,
            ILogger<EmployerController> logger)
        {
            _unitOfWork = unitOfWork;
            _hubContext = hubContext;
            _logger = logger;
        }

        [HttpGet("GetAllEmployerJob")]
        public async Task<IActionResult> GetAllEmployerJob()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var allJobs = await _unitOfWork.Job.GetAll(x => x.PublisherId == userId);

            var allJobsDTO = allJobs.Select(x => new GetAllJobsForEmployerDTO
            {
                Id = x.Id,
                PublisherId = x.PublisherId,
                Title = x.Title,
                SalaryRange = x.SalaryRange,
                Location = x.Location,
                CreatedAt = x.CreatedAt
            }).ToList();

            return Ok(allJobsDTO);
        }

        [HttpGet("GetAllApplicationsForEmployer/{JobId:guid}")]
        public async Task<IActionResult> GetAllApplicationsForEmployer(Guid JobId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // التحقق إن الـ Job بتاعت الـ Employer ده بالظبط
            var job = await _unitOfWork.Job.GetBy(j => j.Id == JobId && j.PublisherId == userId);
            if (job == null)
                return NotFound(new { Message = "Job not found or you do not have access to it." });

            var allApplications = await _unitOfWork.Application.GetAll(
                x => x.JobId == JobId,
                wordInclude: "ApplicationScores,Profile,Profile.User"
            );

            if (allApplications == null || !allApplications.Any())
                return NotFound("No applications found for the specified job.");

            var allApplicationsDTO = allApplications.Select(x => new AllApplicationsForEmployerDTO
            {
                ApplicationId = x.Id,
                JobId = x.JobId,
                ProfileId = x.ProfileId,
                AppliedAt = x.AppliedAt,
                Status = x.Status,
                FullName = $"{x.Profile?.User?.FirstName} {x.Profile?.User?.LastName}".Trim(),
                InterviewScore = x.ApplicationScores?.FirstOrDefault()?.InterviewScore ?? 0,
                OverallScore = x.ApplicationScores?.FirstOrDefault()?.OverallScore ?? 0,
                ResumeMatchScore = x.ApplicationScores?.FirstOrDefault()?.ResumeMatchScore ?? 0
            }).ToList();

            return Ok(allApplicationsDTO);
        }

        [HttpGet("DetailsOfUserProfile/{ApplicationId:guid}")]
        public async Task<IActionResult> DetailsOfUserProfile(Guid ApplicationId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var application = await _unitOfWork.Application.GetBy(
                x => x.Id == ApplicationId,
                wordInclude: "Profile,Profile.User,Profile.Educations,Profile.Experiences,Profile.projects,Profile.ProfileSkill.Skill,Profile.Resumes,Job"
            );

            if (application == null)
                return NotFound(new { Message = "Application not found." });

            // التحقق إن الـ Job بتاعت الـ Employer ده
            if (application.Job?.PublisherId != userId)
                return Forbid();

            var baseUrl = $"{Request.Scheme}://{Request.Host}";

            var rawPhoneNumber = application.Profile?.User?.PhoneNumber;
            var validatedPhoneNumber = string.IsNullOrWhiteSpace(rawPhoneNumber) || rawPhoneNumber == "0000000000000"
                ? "N/A"
                : rawPhoneNumber;

            var userProfileDTO = new UserProfileDetailsDTO
            {
                ApplicationId = application.Id,
                JobId = application.JobId,
                ProfileId = application.ProfileId,
                AppliedAt = application.AppliedAt,
                StatusOfApplication = application.Status,
                FullName = $"{application.Profile?.User?.FirstName} {application.Profile?.User?.LastName}".Trim(),
                Email = application.Profile?.User?.Email ?? "N/A",
                PhoneNumber = validatedPhoneNumber,
                Bio = application.Profile?.Bio ?? "No bio provided.",

                Resumes = application.Profile?.Resumes?
                    .Select(r => $"{baseUrl}/{r.FileUrl.Replace("\\", "/").TrimStart('/')}")
                    .ToList() ?? new List<string>(),

                Educations = application.Profile?.Educations?.Select(e => new EducationDTO
                {
                    Degree = e.Degree,
                    FieldOfStudy = e.FieldOfStudy,
                    Institution = e.Institution,
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    Grade = e.Grade
                }).ToList() ?? new List<EducationDTO>(),

                Experiences = application.Profile?.Experiences?.Select(ex => new ExperienceDTO
                {
                    CompanyName = ex.CompanyName,
                    JobTitle = ex.JobTitle,
                    Description = ex.Description,
                    Location = ex.Location,
                    StartDate = ex.StartDate,
                    EndDate = ex.EndDate,
                    IsCurrent = ex.IsCurrent == 1
                }).ToList() ?? new List<ExperienceDTO>(),

                Projects = application.Profile?.projects?.Select(p => new ProjectDTO
                {
                    Title = p.Title,
                    Description = p.Description,
                    Link = p.Link ?? "N/A",
                    ToolsUsed = p.ToolsUsed
                }).ToList() ?? new List<ProjectDTO>(),

                Skills = application.Profile?.ProfileSkill?
                    .Where(ps => ps.Skill != null)
                    .Select(ps => ps.Skill.SkillName)
                    .ToList() ?? new List<string>()
            };

            return Ok(userProfileDTO);
        }
        [HttpPut("AcceptApplication/{applicationId:guid}")]
        public async Task<IActionResult> AcceptApplication(Guid applicationId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var application = await _unitOfWork.Application
                .GetBy(x => x.Id == applicationId, wordInclude: "Profile,Job");

            if (application == null)
                return NotFound(new { Message = "Application not found." });

            if (application.Job?.PublisherId != userId)
                return Forbid();

            if (application.Status == "Accepted" || application.Status == "Rejected")
                return BadRequest(new { Message = $"This application has already been {application.Status.ToLower()}." });

            try
            {
                application.Status = "Accepted";
                application.RejectionReason = null;
                _unitOfWork.Application.Update(application);

                var notification = new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = application.Profile?.UserId,
                    Message = $"Your application for the job '{application.Job?.Title}' has been accepted.",
                    CreatedAt = DateTime.UtcNow,
                    Type = (int)Helper.NotificationType.ApplicationStatusUpdate,
                    IsRead = false
                };
                await _unitOfWork.Notification.AddAsync(notification);

                await _unitOfWork.CompleteAsync();

                await _hubContext.Clients.User(application.Profile?.UserId)
                    .SendAsync("ReceiveNotification", new { Message = notification.Message });

                return Ok(new { Message = "Application accepted successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AcceptApplication failed for application: {ApplicationId}", applicationId);
                return StatusCode(500, new { Message = "An error occurred while accepting the application." });
            }
        }

        [HttpPut("RejectApplication/{applicationId:guid}")]
        public async Task<IActionResult> RejectApplication(Guid applicationId, [FromBody] string reasonOfReject)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var application = await _unitOfWork.Application
                .GetBy(x => x.Id == applicationId, wordInclude: "Profile,Job");

            if (application == null)
                return NotFound(new { Message = "Application not found." });

            if (application.Job?.PublisherId != userId)
                return Forbid();

            if (application.Status == "Accepted" || application.Status == "Rejected")
                return BadRequest(new { Message = $"This application has already been {application.Status.ToLower()}." });

            if (string.IsNullOrWhiteSpace(reasonOfReject))
                return BadRequest(new { Message = "Rejection reason is required." });

            try
            {
                application.Status = "Rejected";
                application.RejectionReason = reasonOfReject;
                _unitOfWork.Application.Update(application);

                var notification = new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = application.Profile?.UserId,
                    Message = $"Your application for the job '{application.Job?.Title}' has been rejected.",
                    CreatedAt = DateTime.UtcNow,
                    Type = (int)Helper.NotificationType.ApplicationStatusUpdate,
                    IsRead = false
                };
                await _unitOfWork.Notification.AddAsync(notification);

                await _unitOfWork.CompleteAsync();

                await _hubContext.Clients.User(application.Profile?.UserId)
                    .SendAsync("ReceiveNotification", new { Message = notification.Message });

                return Ok(new { Message = "Application rejected successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RejectApplication failed for application: {ApplicationId}", applicationId);
                return StatusCode(500, new { Message = "An error occurred while rejecting the application." });
            }
        }
    }
}
