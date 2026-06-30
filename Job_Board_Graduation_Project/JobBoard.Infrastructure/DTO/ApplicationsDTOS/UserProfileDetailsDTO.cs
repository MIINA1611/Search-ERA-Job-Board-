using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobBoard.Infrastructure.DTO.CVServicesDTOS;

namespace JobBoard.Infrastructure.DTO.ApplicationsDTOS
{
    public class UserProfileDetailsDTO
    {
        public Guid ApplicationId { get; set; }
        public Guid JobId { get; set; }
        public Guid ProfileId { get; set; }
        public DateTime AppliedAt { get; set; }
        public string? StatusOfApplication { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public List<string> Resumes { get; set; } = new List<string>();
        public List<EducationDTO> Educations { get; set; } = new List<EducationDTO>();
        public List<ExperienceDTO> Experiences { get; set; } = new List<ExperienceDTO>();
        public List<ProjectDTO> Projects { get; set; } = new List<ProjectDTO>();
        public List<string> Skills { get; set; } = new List<string>();
    }
}
