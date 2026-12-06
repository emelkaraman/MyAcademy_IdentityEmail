using MyAcademy_IdentityEmail.Entities;

namespace MyAcademy_IdentityEmail.Models
{
    public record MailboxItem(Message Message, bool IsStarred, MailLabel? Label, string? SenderName);
    public record MailboxRowViewModel(Message Message, string Address, string Icon, string? Label);
    public record MailboxFolderViewModel(string Title, string Action, IReadOnlyList<MailboxItem> Items,
        MailLabel? Label = null, string Query = "", bool UnreadOnly = false, int Total = 0, int Unread = 0);
    public record DashboardViewModel(int Inbox, int Sent, int Unread, int Starred, int Drafts, int Trash,
        string[] Days, int[] ReceivedPerDay, int[] SentPerDay);
    public record MailboxNavigationViewModel(int Unread, int Starred, int Drafts, int Trash);
}
