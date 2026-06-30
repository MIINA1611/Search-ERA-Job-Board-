using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class Skill
    {
        [Key]
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Skill name is required")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Skill name must be between 2 and 100 characters")]
        public string SkillName { get; set; } = string.Empty;

        // --- Navigation Properties ---

        // الربط مع المتقدمين (مين عنده المهارة دي؟)
        public virtual ICollection<ProfileSkill> ProfileSkills { get; set; } = new HashSet<ProfileSkill>();

        // الربط مع الوظائف (إيه الوظيفة اللي محتاجة المهارة دي؟)
        public virtual ICollection<JobSkill> JobSkills { get; set; } = new HashSet<JobSkill>();
    }
}

