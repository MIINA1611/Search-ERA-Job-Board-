using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.AdminDashboardDTOS
{
    public class AllEmployersDTO
    {
        public string Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public int CurrentStatus { get; set; }
        public string UserType { get; set; }
    }
}
