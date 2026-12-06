namespace MyAcademy_IdentityEmail.Entities
{
    // Taslaklar, gönderilene kadar mesaj kutularında görünmeyen kişisel kayıtlardır.
    public class MessageDraft
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string ReceiverEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string MessageDetail { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
        public byte[] Version { get; set; } = [];
    }
}
