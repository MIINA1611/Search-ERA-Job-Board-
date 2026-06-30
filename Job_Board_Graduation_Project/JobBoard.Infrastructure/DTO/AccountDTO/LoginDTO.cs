using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobBoard.Infrastructure.DTO.AccountDTO
{
    public class LoginDTO
    {
        // 1. يمنع ترك الحقل فارغاً
        [Required(ErrorMessage = "Email is required.")]

        // 2. يتأكد إن الصيغة صحيحة (فيه @ و نقطة ونهاية منطقية)
        [EmailAddress(ErrorMessage = "Invalid Email Address format.")]

        // 3. (اختياري) تحديد أقصى طول مطابق لقواعد بيانات Identity
        [StringLength(256, ErrorMessage = "Email cannot exceed 256 characters.")]
        public string Email { get; set; }
        [Required(ErrorMessage = "Password is required.")]
        // تحديد حد أدنى للباسورد (مثلاً 6 أو 8 حروف) لضمان الأمان
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long.")]
        [DataType(DataType.Password)]

        public string Password { get; set; }
    }
}
