using System.Security.Claims;
using Job_Board_Graduation_Project.Hubs;
using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.CompanyDTOS;
using JobBoard.Infrastructure.DTO.CompanyReview;
using JobBoard.Infrastructure.DTO.CompanyReviewDTOS;
using JobBoard.Infrastructure.MappingHelper;
using JobBoard.Infrastructure.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Job_Board_Graduation_Project.Controllers.UserServices
{
    [Route("api/[controller]")]
    [ApiController]
    public class CompanyReviewController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly JobMapper _jobMapper;

        public CompanyReviewController(IUnitOfWork unitOfWork, JobMapper jobMapper)
        {
            _unitOfWork = unitOfWork;
            _jobMapper = jobMapper;
        }
        [HttpGet("GetCompanyReviews/{companyId:guid}")]
        public async Task<IActionResult> GetCompanyReviews(Guid companyId)
        {
            var company = await _unitOfWork.Company.GetBy(c => c.Id == companyId);
            if (company == null)
                return NotFound("Company not found.");

            var reviews = await _unitOfWork.CompanyReview.GetAll(
                cr => cr.CompanyId == companyId,
                wordInclude: "User"
            );

            var orderedReviews = reviews.OrderByDescending(r => r.CreatedAt);

            var reviewDTOs = orderedReviews.Select(cr => new GetCompanyReviewsDTO
            {
                Id = cr.Id,
                CompanyId = cr.CompanyId,
                UserId = cr.UserId,
                ReviewerName = cr.User != null ? $"{cr.User.FirstName} {cr.User.LastName}" : "Anonymous",
                Rating = cr.Rating,
                Comment = cr.Comment,
                CreatedAt = cr.CreatedAt,
            }).ToList();

            return Ok(new
            {
                Reviews = reviewDTOs // خلي اسمها Reviews عشان تكون واضحة للـ Front-end
            });
        }
        [HttpPost("AddCompanyReview")]
        [Authorize(Roles= Helper.JobSeekerRole)]
        public async Task<IActionResult> AddCompanyReview([FromBody] AddReviewDTO addReviewDTO)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Check if the user has already reviewed this company to prevent duplicates
            var existingReview = await _unitOfWork.CompanyReview.GetBy(r => r.UserId == userId && r.CompanyId == addReviewDTO.CompanyId);
            if (existingReview != null)
                return BadRequest("You have already reviewed this company.");
            // 2. هنجيب الشركة عشان نحدث الـ Average والـ Count
            var company = await _unitOfWork.Company.GetBy(x=>x.Id == addReviewDTO.CompanyId);
            if (company == null)
                return NotFound("Company not found.");
            var newReview = new CompanyReview
            {
                Id = Guid.NewGuid(),
                CompanyId = addReviewDTO.CompanyId,
                UserId = userId!,
                Rating = addReviewDTO.Rating,
                Comment = addReviewDTO.Comment,
                CreatedAt = DateTime.UtcNow
            };
            // 3. حسبة المتوسط الجديد (Rolling Average)
            // بنضرب المتوسط القديم في العدد القديم عشان نجيب مجموع النجوم الكلي، ونزود عليهم الجديد
            double totalPoints = (company.AverageRating * company.ReviewCount) + addReviewDTO.Rating;

            company.ReviewCount += 1;
            company.AverageRating = Math.Round(totalPoints / company.ReviewCount, 1);
            await _unitOfWork.CompanyReview.AddAsync(newReview);
            _unitOfWork.Company.Update(company); // بنحدث الشركة في الـ Change Tracker
            await _unitOfWork.CompleteAsync();

            return Ok(new
            {
                Message = "Review added successfully",
                NewRating = company.AverageRating,
                TotalReviews = company.ReviewCount
            });
        }


        [HttpGet("GetCompanyDetailsById/{companyId}")]
        public async Task<IActionResult> GetCompanyDetailsById(Guid companyId)
        {
            var company = await _unitOfWork.Company.GetBy(c => c.Id == companyId, wordInclude: "Employer");
            if (company == null)
                return NotFound();
            var countOfJobs = await _unitOfWork.Job.CountAsync(j => j.CompanyId == companyId);
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var companyDTO = new GetCompanyDetailsDTO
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
                ReviewCount = company.ReviewCount,
                CountOfJobForThisCompany = countOfJobs
            };
            return Ok(companyDTO);
        }

        [HttpGet("GetAllJobsForSpecificCompany/{companyId:guid}")]
        public async Task<IActionResult> GetAllJobsForSpecificCompany(Guid companyId)
        {
            var jobs = await _unitOfWork.Job.GetAll(x => x.Status == (int)Helper.JobStatus.Open && x.CompanyId == companyId , wordInclude: "Company");
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var JobDTO = jobs.Select(p => _jobMapper.GetJobs(p, baseUrl)).ToList();
            return Ok(JobDTO);
        }
    }
}
