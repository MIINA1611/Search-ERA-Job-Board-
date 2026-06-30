using System.Security.Claims;
using System.Security.Cryptography.Xml;
using Humanizer;
using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.CompanyDTOS;
using JobBoard.Infrastructure.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Job_Board_Graduation_Project.Controllers.UserServices
{
    [Route("api/[controller]")]
    [ApiController]
    public class CompanyController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public CompanyController(IUnitOfWork unitOfWork, IWebHostEnvironment webHostEnvironment)
        {
            _unitOfWork = unitOfWork;
            _webHostEnvironment = webHostEnvironment;
        }

        [HttpGet("GetAllCompanies")]
        public async Task<IActionResult> GetAllCompanies()
        {
            var companies = await _unitOfWork.Company.GetAll(x => x.Status == (int)Helper.CompanyStatus.Approved, wordInclude: "Employer");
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

        [HttpGet("GetCompanyById/{id}")]
        public async Task<IActionResult> GetCompanyById(Guid id)
        {
            var company = await _unitOfWork.Company.GetBy(c => c.Id == id && c.Status == (int)Helper.CompanyStatus.Approved, wordInclude: "Employer");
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


        [HttpPost("AddCompany")]
        [Authorize(Roles = Helper.EmployerRole + "," + Helper.AdminRole)]
        public async Task<IActionResult> AddCompany([FromForm] CreateCompanyDTO createCompanyDTO)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var CompanyExistForUser= await _unitOfWork.Company.GetAll(c => c.EmployerId == userId);
            if(CompanyExistForUser.Any())
                return BadRequest("You already have a company profile.");

            createCompanyDTO.EmployerId = userId;
            string LogoURL = string.Empty;
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // ١. بنستخدم الـ Property اللي في الـ DTO علطول
            if (createCompanyDTO.LogoFile != null && createCompanyDTO.LogoFile.Length > 0)
            {
                var file = createCompanyDTO.LogoFile;
                string extension = Path.GetExtension(file.FileName);
                string imageName = $"{Guid.NewGuid()}{extension}";

                // ٢. التأكد من المسار الفيزيائي على السيرفر (wwwroot)
                string directoryPath = Path.Combine(_webHostEnvironment.WebRootPath, Helper.ImgagCompanyPath);

                if (!Directory.Exists(directoryPath))
                    Directory.CreateDirectory(directoryPath);

                string filePath = Path.Combine(directoryPath, imageName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // ٣. تخزين المسار النسبي في الداتابيز
                // الـ "/" في الأول مهمة جداً عشان الـ Mapper اللي عملناه
                LogoURL = $"/{Helper.ImgagCompanyPath}/{imageName}";
            }

            var company = new Company
            {
                Id = Guid.NewGuid(),
                CompanyName = createCompanyDTO.CompanyName,
                EmployerId = createCompanyDTO.EmployerId,
                Description = createCompanyDTO.Description,
                LogoUrl = LogoURL,
                Industry = createCompanyDTO.Industry,
                Website = createCompanyDTO.Website,
                AverageRating = 0.00,
                ReviewCount = 0
            };
            await _unitOfWork.Company.AddAsync(company);
            await _unitOfWork.CompleteAsync();
            return Ok();

        }

        [HttpDelete("DeleteCompany")]
        [Authorize(Roles = Helper.AdminRole)]
        public async Task<IActionResult> DeleteCompany(Guid id)
        {
            var company = await _unitOfWork.Company.GetBy(c => c.Id == id);
            if (company == null)
                return NotFound();
            _unitOfWork.Company.DeleteAlways(company);
            await _unitOfWork.CompleteAsync();
            return Ok("Delete has Successfully!");
        }
    }
}
