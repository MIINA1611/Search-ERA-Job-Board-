using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class SearchHistory
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Search term is required")]
        [StringLength(200, ErrorMessage = "Search term cannot exceed 200 characters")]
        public string SearchTerm { get; set; } = string.Empty;

        // الحقل ده ممكن تخزن فيه الـ Filters اللي اليوزر اختارها (زي الموقع أو المرتب) كـ JSON string
        public string? FilterCriteria { get; set; }

        // مهم جداً لترتيب عمليات البحث من الأحدث للأقدم
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey(nameof(UserId))]
        public virtual ApplicationUser? User { get; set; }
    }
}
