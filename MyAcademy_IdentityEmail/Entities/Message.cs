namespace MyAcademy_IdentityEmail.Entities
{
    public class Message
    {
        public string MessageID { get; set; }
        public string ReceiverEmail { get; set; }
        public string SenderEmail { get; set; }
        public string Subject { get; set; }
        public DateTime SendDate { get; set; }
        public string MessageDetail { get; set; }
        public bool IsRead { get; set; }
        public int CategoryID { get; set; }
        public Category Category { get; set; }
    }
}
