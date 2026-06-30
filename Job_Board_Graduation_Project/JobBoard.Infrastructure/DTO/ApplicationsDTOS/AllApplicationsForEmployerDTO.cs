using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.ApplicationsDTOS
{
    public class AllApplicationsForEmployerDTO
    {
        public Guid ApplicationId { get; set; }
        public Guid JobId { get; set; }
        public Guid ProfileId { get; set; }
        public DateTime AppliedAt { get; set; }
        public string Status { get; set; }
        public string FullName { get; set; }
        public double InterviewScore { get; set; }
        public double OverallScore { get; set; }
        public double ResumeMatchScore { get; set; }

    }
}
