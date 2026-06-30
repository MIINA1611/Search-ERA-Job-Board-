using JobBoard.Domain.Model;
using JobBoard.Infrastructure.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Client;

namespace Job_Board_Graduation_Project.Controllers.UserServices
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = Helper.AdminRole)]
    public class AnalysisForAdminDashboardController : ControllerBase
    {

        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<ApplyJobController> _logger;

        public AnalysisForAdminDashboardController(IUnitOfWork unitOfWork, ILogger<ApplyJobController> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }


        [HttpGet("GetEmploymentRate")]
        public async Task<IActionResult> GetEmploymentRate()
        {
            try
            {
                var allApplications = await _unitOfWork.Application.GetAll(x => true);

                if (allApplications == null || !allApplications.Any())
                    return Ok(new { Message = "No applications found.", Data = new object() });

                var total = allApplications.Count();
                var accepted = allApplications.Count(x => x.Status == Helper.AcceptedApplication);

                return Ok(new
                {
                    Message = "Employment rate calculated successfully.",
                    Data = new
                    {
                        TotalApplications = total,
                        AcceptedApplications = accepted,
                        EmploymentRate = total > 0 ? Math.Round((double)accepted / total * 100, 2) : 0
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetEmploymentRate failed.");
                return StatusCode(500, new { Message = "Failed to calculate employment rate." });
            }
        }

        [HttpGet("GetApplicationsDistribution")]
        public async Task<IActionResult> GetApplicationsDistribution()
        {
            try
            {
                var allApplications = await _unitOfWork.Application.GetAll(x => true);

                if (allApplications == null || !allApplications.Any())
                    return Ok(new { Message = "No applications found.", Data = new object() });

                var total = allApplications.Count();

                return Ok(new
                {
                    Message = "Applications distribution calculated successfully.",
                    Data = new
                    {
                        Total = total,
                        Pending = allApplications.Count(x => x.Status == Helper.PendingApplication),
                        Reviewed = allApplications.Count(x => x.Status == Helper.ReviewedApplication),
                        Interviewing = allApplications.Count(x => x.Status == Helper.InterviewingApplication),
                        Accepted = allApplications.Count(x => x.Status == Helper.AcceptedApplication),
                        Rejected = allApplications.Count(x => x.Status == Helper.RejectedApplication)
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetApplicationsDistribution failed.");
                return StatusCode(500, new { Message = "Failed to calculate applications distribution." });
            }
        }

        [HttpGet("GetTopSkills")]
        public async Task<IActionResult> GetTopSkills()
        {
            try
            {
                var allJobSkills = await _unitOfWork.JobSkill.GetAll(
                    x => true,
                    wordInclude: "Skill"
                );

                if (allJobSkills == null || !allJobSkills.Any())
                    return Ok(new { Message = "No skills found.", Data = new List<object>() });

                var topSkills = allJobSkills
                    .GroupBy(x => x.SkillId)
                    .Select(g => new
                    {
                        SkillName = g.First().Skill?.SkillName ?? "Unknown",
                        Count = g.Count()
                    })
                    .OrderByDescending(x => x.Count)
                    .Take(10)
                    .ToList();

                return Ok(new
                {
                    Message = "Top skills calculated successfully.",
                    Data = topSkills
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetTopSkills failed.");
                return StatusCode(500, new { Message = "Failed to calculate top skills." });
            }
        }
    }
}
