using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Domain.Model
{
    public class ProfileSkill
    {
        [Key]
        public Guid Id { get; set; } // عشان يفضل السيستم متناسق مع الـ JobSkill

        [Required]
        public Guid ProfileId { get; set; }

        [Required]
        public Guid SkillId { get; set; }

        // --- Navigation Properties ---

        [ForeignKey(nameof(ProfileId))]
        public virtual Profile? Profile { get; set; }

        [ForeignKey(nameof(SkillId))]
        public virtual Skill? Skill { get; set; }
    }
}
