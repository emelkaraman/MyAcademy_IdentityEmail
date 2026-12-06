using System.ComponentModel.DataAnnotations;

namespace MyAcademy_IdentityEmail.Models
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Adını gir.")]
        public string Name { get; set; } = string.Empty;
        [Required(ErrorMessage = "Soyadını gir.")]
        public string Surname { get; set; } = string.Empty;
        public IFormFile? Photo { get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? PhotoUrl { get; set; }
    }

    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "E-posta adresini gir.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi gir.")]
        public string Email { get; set; } = string.Empty;
    }

    public class NewPasswordViewModel
    {
        [Required(ErrorMessage = "Yeni şifreni gir.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni şifreni tekrar gir.")]
        [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class ResetPasswordViewModel : NewPasswordViewModel
    {
        [Required]
        public string UserId { get; set; } = string.Empty;
        [Required]
        public string Token { get; set; } = string.Empty;
    }

    public class ChangePasswordViewModel : NewPasswordViewModel
    {
        [Required(ErrorMessage = "Mevcut şifreni gir.")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;
    }
}
