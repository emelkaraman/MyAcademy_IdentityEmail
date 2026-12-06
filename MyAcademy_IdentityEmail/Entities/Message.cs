namespace MyAcademy_IdentityEmail.Entities
{
    public class Message
    {
        public int MessageID { get; set; }
        public string ReceiverEmail { get; set; } = string.Empty;
        public string SenderEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public DateTime SendDate { get; set; }
        public string MessageDetail { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public int? CategoryID { get; set; }
        public Category? Category { get; set; }
    }
}
