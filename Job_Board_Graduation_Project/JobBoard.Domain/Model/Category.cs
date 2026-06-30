using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class Category
    {
        [Key]
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Category name is required")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Category name must be between 3 and 100 characters")]
        public string CategoryName { get; set; } = string.Empty;

        // --- Navigation Properties ---

        // One-to-Many: A category can have many jobs
        public virtual ICollection<Job> Jobs { get; set; } = new HashSet<Job>();
    }
}
