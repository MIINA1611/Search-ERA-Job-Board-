using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.UsersDTOS
{
    public class GetAllUsersDTO
    {

        public string FullName { get; set; }
        [Required(ErrorMessage = "Status is required")]
        [Range(0, 5, ErrorMessage = "Status must be between 0 and 5")]
        public int CurrentStatus { get; set; }
        public string Email { get; set; }
        public string UserType { get; set; }
    }
}
