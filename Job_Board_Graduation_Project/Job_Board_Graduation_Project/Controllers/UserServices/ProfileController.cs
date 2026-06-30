using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.CVServicesDTOS;
using JobBoard.Infrastructure.DTO.ProfileDTOS;
using JobBoard.Infrastructure.Repository;
using JobBoard.Infrastructure.Repository.IServicesRepository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Security.Claims;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Job_Board_Graduation_Project.Controllers.UserServices
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProfileController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IGeminiService _geminiService;
        private readonly ILogger<ProfileController> _logger;
        public ProfileController(IUnitOfWork unitOfWork, IWebHostEnvironment webHostEnvironment, IGeminiService geminiService, ILogger<ProfileController> logger)
        {
            _unitOfWork = unitOfWork;
            _webHostEnvironment = webHostEnvironment;
            _geminiService = geminiService;
            _logger = logger;
        }


        [HttpGet("GetProfile")]
        [Authorize(Roles = Helper.JobSeekerRole + "," + Helper.EmployerRole)]
        public async Task<IActionResult> GetProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var profile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);
            if (profile == null)
                return NotFound();
            var user = await _unitOfWork.ApplicationUser.GetBy(p => p.Id == userId);

            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var profileDTO = new GetProfileDTO()
            {
                UserId =user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Bio = profile.Bio,
                GitHubURL = profile?.GitHubURL,  
                LinkedInURL = profile?.LinkedInURL,
                WebsiteURL = profile?.WebsiteURL,
                PhotoURL = string.IsNullOrEmpty(profile.PhotoURL)
                   ? null
                   : $"{baseUrl}{profile.PhotoURL}"
            };
            return Ok(profileDTO);
        }

        [HttpPost("CompleteProfile")]
        [Authorize(Roles = Helper.JobSeekerRole + "," + Helper.EmployerRole)]
        public async Task<IActionResult> CompleteProfile([FromForm] ProfileDTO dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var ComProfile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);
            if (ComProfile == null) return NotFound();
            if (!ModelState.IsValid) return BadRequest("Data Invalid");

            if (dto.PhotoFile != null && dto.PhotoFile.Length > 0)
            {
                string extension = Path.GetExtension(dto.PhotoFile.FileName);
                string imageName = $"{Guid.NewGuid()}{extension}";
                string directoryPath = Path.Combine(_webHostEnvironment.WebRootPath, Helper.ImgagUserPath);
                if (!Directory.Exists(directoryPath)) Directory.CreateDirectory(directoryPath);
                string filePath = Path.Combine(directoryPath, imageName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await dto.PhotoFile.CopyToAsync(stream);
                }
                ComProfile.PhotoURL = $"/{Helper.ImgagUserPath}/{imageName}";
            }

            if (!string.IsNullOrWhiteSpace(dto.Bio))
                ComProfile.Bio = dto.Bio;

            if (!string.IsNullOrWhiteSpace(dto.LinkedInURL))
                ComProfile.LinkedInURL = dto.LinkedInURL;

            if (!string.IsNullOrWhiteSpace(dto.GitHubURL))
                ComProfile.GitHubURL = dto.GitHubURL;

            if (!string.IsNullOrWhiteSpace(dto.WebsiteURL))
                ComProfile.WebsiteURL = dto.WebsiteURL;

            _unitOfWork.Profile.Update(ComProfile);
            await _unitOfWork.CompleteAsync();
            return Ok("Successfully Completed");
        }

        [HttpPut("UpdateProfile")]
        [Authorize(Roles = Helper.JobSeekerRole + "," + Helper.EmployerRole)]
        public async Task<IActionResult> UpdateProfile([FromForm] ProfileDTO dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var existingProfile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);
            if (existingProfile == null) return NotFound();
            if (!ModelState.IsValid) return BadRequest("Data Invalid");

            if (dto.PhotoFile != null && dto.PhotoFile.Length > 0)
            {
                if (!string.IsNullOrEmpty(existingProfile.PhotoURL))
                {
                    var oldPath = Path.Combine(_webHostEnvironment.WebRootPath, existingProfile.PhotoURL.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                }

                string imageName = $"{Guid.NewGuid()}{Path.GetExtension(dto.PhotoFile.FileName)}";
                string directoryPath = Path.Combine(_webHostEnvironment.WebRootPath, Helper.ImgagUserPath);
                if (!Directory.Exists(directoryPath)) Directory.CreateDirectory(directoryPath);
                string filePath = Path.Combine(directoryPath, imageName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await dto.PhotoFile.CopyToAsync(stream);
                }
                existingProfile.PhotoURL = $"/{Helper.ImgagUserPath}/{imageName}";
            }

            if (!string.IsNullOrWhiteSpace(dto.Bio))
                existingProfile.Bio = dto.Bio;

            if (!string.IsNullOrWhiteSpace(dto.LinkedInURL))
                existingProfile.LinkedInURL = dto.LinkedInURL;

            if (!string.IsNullOrWhiteSpace(dto.GitHubURL))
                existingProfile.GitHubURL = dto.GitHubURL;

            if (!string.IsNullOrWhiteSpace(dto.WebsiteURL))
                existingProfile.WebsiteURL = dto.WebsiteURL;

            _unitOfWork.Profile.Update(existingProfile);
            await _unitOfWork.CompleteAsync();
            return Ok("Successfully Updated");
        }

        // DELETE: api/profile/{id}
        [HttpDelete("DeleteProfile")]
        [Authorize(Roles = Helper.AdminRole)]
        public async Task<IActionResult> DeleteProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var profile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);

            if (profile == null)
                return NotFound();

            var user = await _unitOfWork.ApplicationUser.GetBy(u => u.Id == userId);

            if (user != null)
            {
                user.CurrentStatus = (int)Helper.UserStatus.Suspended;

                _unitOfWork.ApplicationUser.Update(user);
                await _unitOfWork.CompleteAsync();
            }

            if (!string.IsNullOrEmpty(profile.PhotoURL))
            {
                var oldPath = Path.Combine(_webHostEnvironment.WebRootPath, profile.PhotoURL.TrimStart('/'));
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
            }
            _unitOfWork.Profile.DeleteAlways(profile);
            await _unitOfWork.CompleteAsync();

            return Ok("Delete Successfully");
        }
        [HttpPost("UploadCV")]
        [Authorize(Roles = Helper.JobSeekerRole + "," + Helper.EmployerRole)]
        public async Task<IActionResult> UploadCV(IFormFile CVFile)
        {
            var UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var profile = await _unitOfWork.Profile.GetBy(p => p.UserId == UserId);

            if (profile == null)
                return NotFound("Profile not found.");

            if (CVFile == null || CVFile.Length == 0)
                return BadRequest("No file uploaded.");

            try
            {
                var existingResume = await _unitOfWork.Resume.GetBy(r => r.ProfileId == profile.Id);
                if (existingResume != null)
                {
                    try
                    {
                        var oldFileName = Path.GetFileName(existingResume.FileUrl);
                        var oldPhysicalPath = Path.Combine(_webHostEnvironment.WebRootPath, Helper.CVPath, oldFileName);
                        if (System.IO.File.Exists(oldPhysicalPath))
                            System.IO.File.Delete(oldPhysicalPath);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to delete old CV file: {FilePath}", existingResume.FileUrl);
                    }
                    _unitOfWork.Resume.DeleteAlways(existingResume);
                }

                var oldExperiences = await _unitOfWork.Experience.GetAll(e => e.ProfileId == profile.Id);
                foreach (var exp in oldExperiences)
                    _unitOfWork.Experience.DeleteAlways(exp);

                var oldEducations = await _unitOfWork.Education.GetAll(e => e.ProfileId == profile.Id);
                foreach (var edu in oldEducations)
                    _unitOfWork.Education.DeleteAlways(edu);

                var oldProjects = await _unitOfWork.Project.GetAll(e => e.ProfileId == profile.Id);
                foreach (var proj in oldProjects)
                    _unitOfWork.Project.DeleteAlways(proj);

                var oldProfileSkills = await _unitOfWork.ProfileSkill.GetAll(ps => ps.ProfileId == profile.Id);
                foreach (var ps in oldProfileSkills)
                    _unitOfWork.ProfileSkill.DeleteAlways(ps);

                string extractedText = "";
                using (var stream = CVFile.OpenReadStream())
                {
                    using (var pdfDocument = UglyToad.PdfPig.PdfDocument.Open(stream))
                    {
                        foreach (var page in pdfDocument.GetPages())
                            extractedText += page.Text;
                    }
                }

                var resumeData = await _geminiService.ExtractFullResumeDataAsync(extractedText);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(CVFile.FileName)}";
                var folderPath = Path.Combine(_webHostEnvironment.WebRootPath, Helper.CVPath);
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                var fullPath = Path.Combine(folderPath, fileName);
                using (var fileStream = new FileStream(fullPath, FileMode.Create))
                {
                    await CVFile.CopyToAsync(fileStream);
                }

                var resumeEntity = new Resume
                {
                    Id = Guid.NewGuid(),
                    ProfileId = profile.Id,
                    FileUrl = $"{Helper.CVPath}/{fileName}",
                    RawText = extractedText,
                    UpdatedAt = DateTime.UtcNow
                };
                await _unitOfWork.Resume.AddAsync(resumeEntity);

                foreach (var exp in resumeData.Experience)
                {
                    await _unitOfWork.Experience.AddAsync(new Experience
                    {
                        Id = Guid.NewGuid(),
                        ProfileId = profile.Id,
                        CompanyName = string.IsNullOrWhiteSpace(exp.CompanyName) ? "N/A" : exp.CompanyName,
                        JobTitle = string.IsNullOrWhiteSpace(exp.JobTitle) ? "N/A" : exp.JobTitle,
                        Description = exp.Description ?? "No description provided.",
                        Location = exp.Location ?? "Not specified",
                        StartDate = exp.StartDate == default ? new DateTime(2000, 1, 1) : exp.StartDate,
                        EndDate = exp.EndDate,
                        IsCurrent = exp.IsCurrent ? 1 : 0
                    });
                }

                foreach (var edu in resumeData.Education)
                {
                    await _unitOfWork.Education.AddAsync(new Education
                    {
                        Id = Guid.NewGuid(),
                        ProfileId = profile.Id,
                        Degree = string.IsNullOrWhiteSpace(edu.Degree) ? "Degree not specified" : edu.Degree,
                        FieldOfStudy = string.IsNullOrWhiteSpace(edu.FieldOfStudy) ? "N/A" : edu.FieldOfStudy,
                        Institution = string.IsNullOrWhiteSpace(edu.Institution) ? "N/A" : edu.Institution,
                        StartDate = edu.StartDate == default ? new DateTime(2000, 1, 1) : edu.StartDate,
                        EndDate = edu.EndDate,
                        Grade = edu.Grade ?? "N/A"
                    });
                }

                foreach (var proj in resumeData.Projects)
                {
                    await _unitOfWork.Project.AddAsync(new Project
                    {
                        Id = Guid.NewGuid(),
                        ProfileId = profile.Id,
                        Title = string.IsNullOrWhiteSpace(proj.Title) ? "Untitled Project" : proj.Title,
                        Description = string.IsNullOrWhiteSpace(proj.Description) || proj.Description.Length < 20
                                      ? "This project was extracted from the CV but has no detailed description."
                                      : proj.Description,
                        Link = proj.Link,
                        ToolsUsed = proj.ToolsUsed ?? "General Technologies"
                    });
                }

                var addedSkills = new Dictionary<string, Skill>(StringComparer.OrdinalIgnoreCase);
                foreach (var skillName in resumeData.Skills)
                {
                    Skill skillEntity;
                    if (addedSkills.TryGetValue(skillName, out var pendingSkill))
                    {
                        skillEntity = pendingSkill;
                    }
                    else
                    {
                        skillEntity = await _unitOfWork.Skill
                            .GetBy(s => s.SkillName.ToLower() == skillName.ToLower());
                        if (skillEntity == null)
                        {
                            skillEntity = new Skill { Id = Guid.NewGuid(), SkillName = skillName };
                            await _unitOfWork.Skill.AddAsync(skillEntity);
                            addedSkills[skillName] = skillEntity;
                        }
                    }
                    await _unitOfWork.ProfileSkill.AddAsync(new ProfileSkill
                    {
                        ProfileId = profile.Id,
                        SkillId = skillEntity.Id
                    });
                }

                await _unitOfWork.CompleteAsync();

                return Ok(new { Message = "CV Uploaded Successfully", Data = resumeData });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CV upload failed for user: {UserId}", UserId);
                return StatusCode(500, new { Message = "An error occurred while uploading the CV, please try again." });
            }
        }
        [HttpGet("GetCVData")]
        [Authorize(Roles = Helper.JobSeekerRole + "," + Helper.EmployerRole)]
        public async Task<IActionResult> GetCVData()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var profile = await _unitOfWork.Profile.GetBy(p => p.UserId == userId);

            if (profile == null) return NotFound();

            // بنجيب "كل" الداتا مش سطر واحد بس
            var educations = await _unitOfWork.Education.GetAll(x => x.ProfileId == profile.Id);
            var experiences = await _unitOfWork.Experience.GetAll(x => x.ProfileId == profile.Id);
            var projects = await _unitOfWork.Project.GetAll(x => x.ProfileId == profile.Id);
            var profileSkills = await _unitOfWork.ProfileSkill.GetAll(ps => ps.ProfileId == profile.Id, wordInclude: "Skill");

            var response = new CVDATADTO
            {
                Experiences = experiences.Select(e => new ExperienceDTO
                {
                    CompanyName = e.CompanyName,
                    JobTitle = e.JobTitle,
                    Description = e.Description,
                    Location = e.Location,
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    IsCurrent = e.IsCurrent == 1
                }).ToList(),

                Educations = educations.Select(edu => new EducationDTO
                {
                    Degree = edu.Degree,
                    FieldOfStudy = edu.FieldOfStudy,
                    Institution = edu.Institution,
                    StartDate = edu.StartDate,
                    EndDate = edu.EndDate,
                    Grade = edu.Grade
                }).ToList(),

                Projects = projects.Select(p => new ProjectDTO
                {
                    Title = p.Title,
                    Description = p.Description,
                    Link = p.Link,
                    ToolsUsed = p.ToolsUsed
                }).ToList(),

                Skills = profileSkills.Select(ps => ps.Skill.SkillName).ToList()
            };

            return Ok(response);
        }
    }
}