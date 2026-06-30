using System.Security.Claims;
using Job_Board_Graduation_Project.Hubs;
using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.AdminDashboardDTOS;
using JobBoard.Infrastructure.DTO.CompanyDTOS;
using JobBoard.Infrastructure.MappingHelper;
using JobBoard.Infrastructure.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace Job_Board_Graduation_Project.Controllers.AdminServices
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = Helper.AdminRole)]
    public class AdminController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly JobMapper _jobMapper;
        private readonly IHubContext<NotificationHub> _hubContext;
        public AdminController(IUnitOfWork unitOfWork, UserManager<ApplicationUser> userManager, JobMapper jobMapper, IHubContext<NotificationHub> hubContext)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _jobMapper = jobMapper;
            _hubContext = hubContext;
        }

        [HttpGet("GetAllCompaniesArePending")]
        public async Task<IActionResult> GetAllCompaniesArePending()
        {
            var companies = await _unitOfWork.Company.GetAll(x => x.Status == (int)Helper.CompanyStatus.Pending, wordInclude: "Employer");
            var baseUrl = $"{Request.Scheme}://{Request.Host}";

            var AllCategoryModel = companies.Select(x => new GetCompanyDTO
            {
                Id = x.Id,
                CompanyName = x.CompanyName,
                NameOfEmoployer = x.Employer != null ? $"{x.Employer.FirstName} {x.Employer.LastName}" : "N/A",
                EmployerId = x.EmployerId,
                Description = x.Description,
                LogoUrl = string.IsNullOrEmpty(x.LogoUrl)
                   ? null
                   : $"{baseUrl}{x.LogoUrl}",
                Industry = x.Industry,
                Website = x.Website,
                AverageRating = x.AverageRating,
                ReviewCount = x.ReviewCount
            }).ToList();
            return Ok(AllCategoryModel);
        }

        [HttpGet("GetCompanyByIdIsPending/{id}")]
        public async Task<IActionResult> GetCompanyByIdIsPending(Guid id)
        {
            var company = await _unitOfWork.Company.GetBy(c => c.Id == id, wordInclude: "Employer");
            if (company == null)
                return NotFound();
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var companyDTO = new GetCompanyDTO
            {
                Id = company.Id,
                CompanyName = company.CompanyName,
                NameOfEmoployer = company.Employer != null ? $"{company.Employer.FirstName} {company.Employer.LastName}" : "N/A",
                EmployerId = company.EmployerId,
                Description = company.Description,
                LogoUrl = string.IsNullOrEmpty(company.LogoUrl)
                   ? null
                   : $"{baseUrl}{company.LogoUrl}",
                Industry = company.Industry,
                Website = company.Website,
                AverageRating = company.AverageRating,
                ReviewCount = company.ReviewCount
            };
            return Ok(companyDTO);
        }

        [HttpPost("ApperoveCompany/{Id}")]
        public async Task<IActionResult> ApproveCompany(Guid Id)
        {
            var Comapny = await _unitOfWork.Company.GetBy(c => c.Id == Id);
            if (Comapny == null)
                return NotFound("Company not found");
            Comapny.Status = (int)Helper.CompanyStatus.Approved;
            Comapny.RejectionReason = null; // مسح أي سبب رفض قديم
            Comapny.IsVerified = true;
            _unitOfWork.Company.Update(Comapny);
            var message = $"Your {Comapny.CompanyName} Company has been Approved!";
            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = Comapny.EmployerId,
                Message = message,
                CreatedAt = DateTime.UtcNow,
                Type = (int)Helper.NotificationType.System,
                IsRead = false,
            };
            await _unitOfWork.Notification.AddAsync(notification);
            await _unitOfWork.CompleteAsync();
            await _hubContext.Clients.User(Comapny.EmployerId).SendAsync("ReceiveNotification", message);
            await _unitOfWork.CompleteAsync();
            return Ok("Company has been approved successfully.");
        }

        [HttpPost("RejectCompany/{Id}")]
        public async Task<IActionResult> RejectCompany(Guid Id, [FromQuery] string reason)
        {
            if (string.IsNullOrEmpty(reason))
                return BadRequest("Please provide a reason for rejection.");

            var Comapny = await _unitOfWork.Company.GetBy(c => c.Id == Id);
            if (Comapny == null)
                return NotFound("Company not found");
            Comapny.Status = (int)Helper.CompanyStatus.Rejected;
            Comapny.RejectionReason = reason;
            Comapny.IsVerified = false;
            _unitOfWork.Company.Update(Comapny);
            var message = $"Your {Comapny.CompanyName} Company has been Rejected!";
            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = Comapny.EmployerId,
                Message = message,
                CreatedAt = DateTime.UtcNow,
                Type = (int)Helper.NotificationType.System,
                IsRead = false,
            };
            await _unitOfWork.Notification.AddAsync(notification);
            await _unitOfWork.CompleteAsync();
            await _hubContext.Clients.User(Comapny.EmployerId).SendAsync("ReceiveNotification", message);
            await _unitOfWork.CompleteAsync();
            return Ok("Company has been rejected successfully.");
        }

        [HttpGet("GetAllJobsArePending")]
        public async Task<IActionResult> GetAllJobsArePending()
        {
            var jobs = await _unitOfWork.Job.GetAll(x => x.Status == (int)Helper.JobStatus.Pending, wordInclude: "Company");
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var JobDTO = jobs.Select(p => _jobMapper.GetJobs(p, baseUrl)).ToList();
            return Ok(JobDTO);
        }
        [HttpGet("GetJobDetailsIsPending/{Id}")]
        public async Task<IActionResult> GetJobDetailsIsPending(Guid Id)
        {
            var job = await _unitOfWork.Job.GetBy(j => j.Id == Id && j.Status == (int)Helper.JobStatus.Pending, wordInclude: "Company");
            if (job == null)
                return NotFound("Job not found.");
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var jobDetailDTO = await _jobMapper.GetDetailsJob(job, baseUrl);
            return Ok(jobDetailDTO);
        }
        [HttpPost("ApproveJob/{Id}")]
        public async Task<IActionResult> ApproveJob(Guid Id)
        {
            var job = await _unitOfWork.Job.GetBy(j => j.Id == Id);
            
            if (job == null)
                return NotFound("Job not found.");
            job.Status = (int)Helper.JobStatus.Open;
 
            _unitOfWork.Job.Update(job);
  
            var message = $"The job title {job.Title} has been Approved!";
            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = job.PublisherId,
                Message = message,
                CreatedAt = DateTime.UtcNow,
                Type = (int)Helper.NotificationType.System,
                IsRead = false,
            };       
            await _unitOfWork.Notification.AddAsync(notification);
            await _unitOfWork.CompleteAsync(); 
            await _hubContext.Clients.User(job.PublisherId).SendAsync("ReceiveNotification", message);
            return Ok("Job has been approved successfully.");
        }
        [HttpPost("RejectJob/{Id}")]
        public async Task<IActionResult> RejectJob(Guid Id, [FromQuery] string reason)
        {
            if (string.IsNullOrEmpty(reason))
                return BadRequest("Please provide a summary for rejection.");

            var job = await _unitOfWork.Job.GetBy(j => j.Id == Id);
            if (job == null)
                return NotFound("Job not found.");
            job.Status = (int)Helper.JobStatus.Rejected; 
            job.Summary = reason; 
            _unitOfWork.Job.Update(job);
            var message = $"The job title {job.Title} has been rejected!";
            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = job.PublisherId,
                Message = message,
                CreatedAt = DateTime.UtcNow,
                Type = (int)Helper.NotificationType.System,
                IsRead = false,
            };
            await _unitOfWork.Notification.AddAsync(notification);
            await _unitOfWork.CompleteAsync();
            await _hubContext.Clients.User(job.PublisherId).SendAsync("ReceiveNotification", message);
            return Ok("Job has been rejected successfully.");
        }
        [HttpGet("GetAllUsers")]
        public async Task<IActionResult> GetAllUsers()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var users = await _unitOfWork.ApplicationUser.GetAll(m => m.Id != userId);
            if (users == null)
                return NotFound("No users found.");

            var AllUsers = users.Select(u => new
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                UserType = u.UserType,
            }).ToList();

            return Ok(AllUsers);
        }
        [HttpPut("LockUnLockUser/{Id}")]
        public async Task<IActionResult> LockUnLockUser(string Id)
        {
            var user = await _unitOfWork.ApplicationUser.GetBy(m => m.Id == Id);
            if (user == null) return NotFound("User not found.");
            if (user.LockoutEnd != null && user.LockoutEnd > DateTime.UtcNow)
            {
                // Unlock the user
                user.LockoutEnd = null;
                _unitOfWork.ApplicationUser.Update(user);
                await _unitOfWork.CompleteAsync();
                return Ok("User has been unlocked successfully.");
            }
            else
            {
                // Lock the user for 1 year
                user.LockoutEnd = DateTime.UtcNow.AddYears(100);
                _unitOfWork.ApplicationUser.Update(user);
                await _unitOfWork.CompleteAsync();
                return Ok("User has been locked successfully.");
            }
        }
        [HttpGet("DashBoard")]
        public async Task<IActionResult> DashBoard()
        {
            var DashBoard = new AdminDashboardDTO()
            {
                TotalUsers = await _unitOfWork.ApplicationUser.CountAsync(x => x.LockoutEnd == null),
                TotalJobs = await _unitOfWork.Job.CountAsync(),
                TotalApplications = await _unitOfWork.Application.CountAsync(),
                TotalEmployers = (await _userManager.GetUsersInRoleAsync(Helper.EmployerRole)).Count(),
                TotalJobSeekers = (await _userManager.GetUsersInRoleAsync(Helper.JobSeekerRole)).Count(),
                TotalCompanies = await _unitOfWork.Company.CountAsync(),
                TotalActiveJobs = await _unitOfWork.Job.CountAsync(x => x.Status == (int)Helper.JobStatus.Open),
                TotalCategory = await _unitOfWork.Category.CountAsync(),
                TotalPendingJobs = await _unitOfWork.Job.CountAsync(x => x.Status == (int)Helper.JobStatus.Pending),
                TotalPendingCompanies = await _unitOfWork.Company.CountAsync(x => x.Status == (int)Helper.CompanyStatus.Pending)
            };
            return Ok(DashBoard);
        }

        [HttpGet("GetAllEmployer")]
        public async Task<IActionResult> GetAllEmployers()
        {
            var Employers = await _unitOfWork.ApplicationUser.GetAll(x => x.UserType == Helper.EmployerRole);

            if (Employers == null)
                return NotFound("No employers found.");

            var EmployerDTO = Employers.Where(x => x.CurrentStatus == (int)Helper.UserStatus.Active).Select(e => new AllEmployersDTO()
            {
                Id = e.Id,
                FullName = $"{e.FirstName} {e.LastName}",
                Email = e.Email,
                CurrentStatus = e.CurrentStatus,
                UserType = e.UserType
            }).ToList();
            return Ok(EmployerDTO);
        }
        [HttpGet("GetAllJobSeekers")]
        public async Task<IActionResult> GetAllJobSeekers()
        {
            var JobSeekers = await _unitOfWork.ApplicationUser.GetAll(x => x.UserType == Helper.JobSeekerRole);

            if (JobSeekers == null)
                return NotFound("No employers found.");

            var JobSeekersDTO = JobSeekers.Where(x=>x.CurrentStatus == (int)Helper.UserStatus.Active).Select(e => new AllEmployersDTO()
            {
                Id = e.Id,
                FullName = $"{e.FirstName} {e.LastName}",
                Email = e.Email,
                CurrentStatus = e.CurrentStatus,
                UserType = e.UserType
            }).ToList();
            return Ok(JobSeekersDTO);
        }

       // [Authorize(Roles = "Admin")] // مهم جداً عشان مش أي حد يكريت آدمن
        [HttpPost("RegisterAdmin")]
        public async Task<IActionResult> RegisterAdmin([FromBody] RegisterForAdminDTO adminDTO)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = new ApplicationUser
            {
                UserName = adminDTO.Email,
                Email = adminDTO.Email,
                FirstName = adminDTO.FirstName,
                LastName = adminDTO.LastName,
                UserType = "Admin", // ثابتة للآدمن
                CurrentStatus = (int)Helper.UserStatus.Active, // الآدمن أكتيف دايماً
                CreatedAt = DateTime.UtcNow,
                EmailConfirmed = true // ممكن تخليها True فوراً طالما الآدمن هو اللي بيكريته
            };

            var result = await _userManager.CreateAsync(user, adminDTO.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
                return BadRequest(ModelState);
            }

            var resRole = await _userManager.AddToRoleAsync(user, "Admin");

            if (!resRole.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                return BadRequest(resRole.Errors);
            }
            return Ok(new { message = "Admin account created successfully." });
        }

    }
}
