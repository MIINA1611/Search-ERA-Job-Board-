using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace JobBoard.Infrastructure.DTO.ProfileDTOS
{
    public class GetProfileDTO
    {
        public string UserId { get; set; }

        public string FirstName { get; set; }
        public string LastName { get; set; }

        public string Email { get; set; }

        [StringLength(500, ErrorMessage = "Bio cannot exceed 500 characters")]
        public string? Bio { get; set; }
        public IFormFile? PhotoFile { get; set; } // For uploading the profile photo

        [Url(ErrorMessage = "Please enter a valid photo URL")]
        [StringLength(2048)]
        public string? PhotoURL { get; set; }

        [Url(ErrorMessage = "Invalid LinkedIn URL")]
        public string? LinkedInURL { get; set; }

        [Url(ErrorMessage = "Invalid GitHub URL")]
        public string? GitHubURL { get; set; }

        [Url(ErrorMessage = "Invalid Website URL")]
        public string? WebsiteURL { get; set; }
    }
}
