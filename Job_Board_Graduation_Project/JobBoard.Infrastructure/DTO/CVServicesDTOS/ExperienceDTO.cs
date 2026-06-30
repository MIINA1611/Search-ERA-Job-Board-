using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.CVServicesDTOS
{
    public class ExperienceDTO
    {
        [Required(ErrorMessage = "Company name is required")]
        [StringLength(150)]
        public string CompanyName { get; set; } = "N/A"; // القيمة الافتراضية

        [Required(ErrorMessage = "Job title is required")]
        public string JobTitle { get; set; } = "N/A";

        public string? Description { get; set; } = "No description provided.";

        public string? Location { get; set; } = "Remote/Not specified";

        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; } = new DateTime(2000, 1, 1); // تاريخ افتراضي

        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }

        public bool IsCurrent { get; set; }
    }
}
