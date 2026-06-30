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
    public class ApplicationScore
    {
        [Key]
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Application ID is required to link the score")]
        public Guid ApplicationId { get; set; }

        [Range(0, 100, ErrorMessage = "Resume match score must be between 0 and 100")]
        public double ResumeMatchScore { get; set; }

        [Range(0, 100, ErrorMessage = "Interview score must be between 0 and 100")]
        public double InterviewScore { get; set; }

        [Range(0, 100, ErrorMessage = "Overall score must be between 0 and 100")]
        public double OverallScore { get; set; }
         // Navigation Property
        [ForeignKey(nameof(ApplicationId))]
        public virtual Application? Application { get; set; }
    }
}
