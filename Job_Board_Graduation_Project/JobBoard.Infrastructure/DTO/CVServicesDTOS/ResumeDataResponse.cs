using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.CVServicesDTOS
{
    public class ResumeDataResponse
    {
        public List<ExperienceDTO> Experience { get; set; } = new();
        public List<ProjectDTO> Projects { get; set; } = new();
        public List<EducationDTO> Education { get; set; } = new();
        public List<string> Skills { get; set; } = new();
    }
}
