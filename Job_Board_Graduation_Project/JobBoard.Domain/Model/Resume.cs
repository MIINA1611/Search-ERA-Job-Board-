using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class Resume
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid ProfileId { get; set; }

        // رابط ملف الـ PDF أو الـ Word المرفوع
        [Required(ErrorMessage = "Resume file is required")]
        [Url(ErrorMessage = "Invalid file URL format")]
        public string FileUrl { get; set; } = string.Empty;

        // الحقل ده "كنز" للـ AI؛ هنا بنخزن النص المستخرج من الملف
        [Required(ErrorMessage = "Resume content must be extracted for AI evaluation")]
        public string RawText { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // --- Navigation Properties ---

        [ForeignKey(nameof(ProfileId))]
        public virtual Profile? Profile { get; set; }

        // لو عايز تربط كل نسخة CV بخبرات محددة تم استخراجها منها
        public virtual ICollection<Experience> Experiences { get; set; } = new HashSet<Experience>();
    }
}
