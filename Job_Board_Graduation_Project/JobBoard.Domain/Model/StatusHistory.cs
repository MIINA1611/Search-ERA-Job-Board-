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
    public class StatusHistory
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid ApplicationId { get; set; }

        // هنا غيرناها لـ int بناءً على رغبتك عشان تساويها بالـ ApplicationStatus Enum
        [Required]
        public int Status { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // تعليق اختياري من الـ HR أو الـ AI عن سبب تغيير الحالة
        [StringLength(1000, ErrorMessage = "Comment cannot exceed 1000 characters")]
        public string? Comment { get; set; }

        // --- Navigation Properties ---

        [ForeignKey(nameof(ApplicationId))]
        public virtual Application? Application { get; set; }
    }
}
