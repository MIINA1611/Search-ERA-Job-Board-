using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class Project
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid ProfileId { get; set; }

        [Required(ErrorMessage = "Project title is required")]
        [StringLength(200, MinimumLength = 3, ErrorMessage = "Title must be between 3 and 200 characters")]
        public string Title { get; set; } = string.Empty;

        // --- التعديل هنا: أصبح إلزامي ---
        [Required(ErrorMessage = "Project description is required for AI evaluation")]
        [StringLength(2000, MinimumLength = 20, ErrorMessage = "Description must be between 20 and 2000 characters")]
        public string Description { get; set; } = string.Empty;

        [Url(ErrorMessage = "Please provide a valid URL (e.g., GitHub or Live Link)")]
        public string? Link { get; set; }

        [StringLength(500)]
        public string? ToolsUsed { get; set; }

        // --- Navigation Properties ---

        [ForeignKey(nameof(ProfileId))]
        public virtual Profile? Profile { get; set; }
    }
}
