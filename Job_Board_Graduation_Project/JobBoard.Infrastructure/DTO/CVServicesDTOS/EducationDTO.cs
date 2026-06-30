using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.CVServicesDTOS
{
    public class EducationDTO
    {
        public string Degree { get; set; } = "N/A";
        public string FieldOfStudy { get; set; } = "N/A";
        public string Institution { get; set; } = "N/A";
        public DateTime StartDate { get; set; } = DateTime.UtcNow;
        public DateTime? EndDate { get; set; }
        public string? Grade { get; set; }
    }
}
