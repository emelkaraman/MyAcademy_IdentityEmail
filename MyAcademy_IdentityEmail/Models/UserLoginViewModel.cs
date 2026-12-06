using System.ComponentModel.DataAnnotations;

namespace MyAcademy_IdentityEmail.Models
{
    public class UserLoginViewModel
    {
        [Required(ErrorMessage = "Kullanıcı adını gir.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifreni gir.")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Beni hatırla")]
        public bool RememberMe { get; set; }
    }
}
