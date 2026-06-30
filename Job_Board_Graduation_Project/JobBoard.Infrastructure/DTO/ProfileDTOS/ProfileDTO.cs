using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.ProfileDTOS
{
    using System.ComponentModel.DataAnnotations;
    using Microsoft.AspNetCore.Http;

    public class ProfileDTO
    {
        [StringLength(500, ErrorMessage = "Bio cannot exceed 500 characters")]
        public string? Bio { get; set; }

        public IFormFile? PhotoFile { get; set; }

        [RegularExpression(@"^(https?://)?([\w\-]+\.)+[\w\-]+(\/[\w\-._~:/?#\[\]@!$&'()*+,;=%]*)?$",
            ErrorMessage = "Invalid LinkedIn URL")]
        public string? LinkedInURL { get; set; }

        [RegularExpression(@"^(https?://)?([\w\-]+\.)+[\w\-]+(\/[\w\-._~:/?#\[\]@!$&'()*+,;=%]*)?$",
            ErrorMessage = "Invalid GitHub URL")]
        public string? GitHubURL { get; set; }

        [RegularExpression(@"^(https?://)?([\w\-]+\.)+[\w\-]+(\/[\w\-._~:/?#\[\]@!$&'()*+,;=%]*)?$",
            ErrorMessage = "Invalid Website URL")]
        public string? WebsiteURL { get; set; }
    }
}
