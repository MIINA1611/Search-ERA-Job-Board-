using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using JobBoard.Domain.Model;

namespace JobBoard.Infrastructure.DTO.CVServicesDTOS
{
    public class CVDATADTO
    {
        public List<ExperienceDTO> Experiences { get; set; } = new();
        public List<EducationDTO> Educations { get; set; } = new();
        public List<ProjectDTO> Projects { get; set; } = new();
        public List<string> Skills { get; set; } = new();
    }
}
