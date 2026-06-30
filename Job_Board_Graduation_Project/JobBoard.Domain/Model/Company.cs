using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static JobBoard.Domain.Model.Helper;

namespace JobBoard.Domain.Model
{
    public class Company
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public string EmployerId { get; set; } = string.Empty; // FK to ApplicationUser

        [Required(ErrorMessage = "Company name is required")]
        [StringLength(200, MinimumLength = 2, ErrorMessage = "Company name must be between 2 and 200 characters")]
        public string CompanyName { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
        public string? Description { get; set; }

        [Url(ErrorMessage = "Please enter a valid URL for the logo")]
        public string? LogoUrl { get; set; }

        [StringLength(100)]
        public string? Industry { get; set; }

        [Url(ErrorMessage = "Please enter a valid website URL")]
        public string? Website { get; set; }
        // في جدول الـ Company
        public double AverageRating { get; set; } 
        public int ReviewCount { get; set; }
        // --- Navigation Properties ---

        [ForeignKey(nameof(EmployerId))]
        public virtual ApplicationUser? Employer { get; set; }
        // أضف هذه الحقول داخل كلاس Company

        [Required]
        public int Status { get; set; } = (int)CompanyStatus.Pending; // الحالة الافتراضية هي بندنج

        public string? RejectionReason { get; set; } // سبب الرفض لو وجد

        public bool IsVerified { get; set; } = false; // هل الأدمن وثق الشركة؟

        // One-to-Many: A company can post many jobs
        public virtual ICollection<Job> Jobs { get; set; } = new HashSet<Job>();

    }
}
