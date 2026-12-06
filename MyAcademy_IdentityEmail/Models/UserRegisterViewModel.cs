using System.ComponentModel.DataAnnotations;

namespace MyAcademy_IdentityEmail.Models
{
    public class UserRegisterViewModel
    {
        [Required(ErrorMessage = "Adını gir.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyadını gir.")]
        public string Surname { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresini gir.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi gir.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kullanıcı adını gir.")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifreni gir.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifreni tekrar gir.")]
        [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
