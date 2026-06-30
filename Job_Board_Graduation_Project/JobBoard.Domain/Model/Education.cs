using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class Education
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid ProfileId { get; set; }

        [Required(ErrorMessage = "Degree is required (e.g., Bachelor's, Master's)")]
        [StringLength(100)]
        public string Degree { get; set; } = string.Empty;

        [Required(ErrorMessage = "Field of study is required (e.g., Computer Science)")]
        [StringLength(200)]
        public string FieldOfStudy { get; set; } = string.Empty;

        [Required(ErrorMessage = "Institution name is required")]
        [StringLength(200)]
        public string Institution { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [DataType(DataType.Date)]
        public DateTime? EndDate { get; set; } // Nullable because the user might still be studying

        [StringLength(50)]
        public string? Grade { get; set; } // GPA or Percentage (Optional)

        // Navigation Property
        [ForeignKey(nameof(ProfileId))]
        public virtual Profile? Profile { get; set; }
    }
}
