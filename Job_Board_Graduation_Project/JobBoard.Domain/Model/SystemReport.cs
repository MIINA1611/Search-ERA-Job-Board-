using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class SystemReport
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public string AdminId { get; set; } = string.Empty;

        // حولناها لـ int عشان تساويها بـ Enum لأنواع التقارير (إحصائيات وظائف، تقارير مستخدمين، الخ)
        [Required]
        public int ReportType { get; set; }

        // هنا بنخزن الداتا الفعلية للتقرير بصيغة JSON عشان نكون مرنين في عرض أي داتا
        [Required(ErrorMessage = "Report data is required")]
        public string JsonData { get; set; } = string.Empty;

        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

        // --- Navigation Properties ---

        [ForeignKey(nameof(AdminId))]
        public virtual ApplicationUser? User { get; set; }
    }
}
