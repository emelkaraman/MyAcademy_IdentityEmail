using MyAcademy_IdentityEmail.Entities;

namespace MyAcademy_IdentityEmail.Models
{
    public record MessageDetailViewModel(Message Message, bool IsRecipient, string? SenderName, MailLabel? Label, bool IsStarred);
}
