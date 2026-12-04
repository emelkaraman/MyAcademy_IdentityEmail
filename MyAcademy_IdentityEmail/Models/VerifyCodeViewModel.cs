using System.ComponentModel.DataAnnotations;

namespace MyAcademy_IdentityEmail.Models
{
    public class VerifyCodeViewModel
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğrulama kodunu girin.")]
        [RegularExpression("[0-9]{6}", ErrorMessage = "Altı haneli doğrulama kodunu girin.")]
        public string Code { get; set; } = string.Empty;
    }
}
