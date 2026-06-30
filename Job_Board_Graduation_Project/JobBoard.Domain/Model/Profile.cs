using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace JobBoard.Domain.Model
{
    public class Profile
    {
        public Guid Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        [StringLength(500, ErrorMessage = "Bio cannot exceed 500 characters")]
        public string? Bio { get; set; }

        [Url(ErrorMessage = "Please enter a valid photo URL")]
        [StringLength(2048)]
        public string? PhotoURL { get; set; }

        [Url(ErrorMessage = "Invalid LinkedIn URL")]
        public string? LinkedInURL { get; set; }

        [Url(ErrorMessage = "Invalid GitHub URL")]
        public string? GitHubURL { get; set; }

        [Url(ErrorMessage = "Invalid Website URL")]
        public string? WebsiteURL { get; set; }

        public ICollection<Resume> Resumes { get; set; } = new HashSet<Resume>();
        public ICollection<ProfileSkill> ProfileSkill { get; set; } = new HashSet<ProfileSkill>();
        public ICollection<Education> Educations { get; set; } = new HashSet<Education>();
        public ICollection<Experience> Experiences { get; set; } = new HashSet<Experience>();
        public ICollection<Project> projects { get; set; } = new HashSet<Project>();
        public ICollection<Application> Applications { get; set; } = new HashSet<Application>(); 

    }
}
