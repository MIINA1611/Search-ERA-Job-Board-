using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class Experience
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid ProfileId { get; set; }

        [Required(ErrorMessage = "Job title is required")]
        [StringLength(150, ErrorMessage = "Job title cannot exceed 150 characters")]
        public string JobTitle { get; set; } = string.Empty;

        [Required(ErrorMessage = "Company name is required")]
        [StringLength(150)]
        public string CompanyName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Location { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; }

        public int IsCurrent { get; set; } // 0 = No, 1 = Yes

        [StringLength(2500, ErrorMessage = "Description is too long")]
        public string? Description { get; set; }

        // Navigation Property
        [ForeignKey(nameof(ProfileId))]
        public virtual Profile? Profile { get; set; }
    }
}
