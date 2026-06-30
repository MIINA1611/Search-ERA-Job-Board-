using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.AdminDashboardDTOS
{
    public class AdminDashboardDTO
    {
        public int TotalJobs { get; set; }
        public int TotalUsers { get; set; }
        public int TotalApplications { get; set; }
        public int TotalEmployers { get; set; }
        public int TotalJobSeekers { get; set; }
        public int TotalActiveJobs { get; set; }
        public int TotalCompanies { get; set; }
        public int TotalPendingJobs { get; set; }
        public int TotalCategory { get; set; }
        public int TotalPendingCompanies { get; set; }

    }
}
