using System.ComponentModel.DataAnnotations;

namespace MyAcademy_IdentityEmail.Models
{
    public class CreateMessageViewModel
    {
        public int? DraftId { get; set; }
        public string? DraftVersion { get; set; }
        [Display(Name = "Alıcı")]
        [Required(ErrorMessage = "Alıcının e-posta adresini girin.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        public string ReceiverEmail { get; set; } = string.Empty;

        [Display(Name = "Konu")]
        [Required(ErrorMessage = "Mesajın konusunu girin.")]
        public string Subject { get; set; } = string.Empty;

        [Display(Name = "Mesaj")]
        [Required(ErrorMessage = "Mesajınızı yazın.")]
        public string MessageDetail { get; set; } = string.Empty;
    }
}
