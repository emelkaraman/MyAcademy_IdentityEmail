namespace MyAcademy_IdentityEmail.Entities
{
    // Gönderen ve alıcı aynı mesaj için ayrı yıldız, çöp ve etiket durumlarına sahiptir.
    public class MailboxState
    {
        public string UserId { get; set; } = string.Empty;
        public int MessageId { get; set; }
        public bool IsStarred { get; set; }
        public bool IsTrashed { get; set; }
        public bool IsRemoved { get; set; }
        public MailLabel? Label { get; set; }
    }

    public enum MailLabel
    {
        [System.ComponentModel.DataAnnotations.Display(Name = "İş")] Work = 1,
        [System.ComponentModel.DataAnnotations.Display(Name = "Kişisel")] Personal,
        [System.ComponentModel.DataAnnotations.Display(Name = "Önemli")] Important,
        [System.ComponentModel.DataAnnotations.Display(Name = "Eğitim")] Education,
        [System.ComponentModel.DataAnnotations.Display(Name = "Finans")] Finance,
        [System.ComponentModel.DataAnnotations.Display(Name = "Diğer")] Other
    }
}
