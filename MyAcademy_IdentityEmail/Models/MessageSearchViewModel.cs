using MyAcademy_IdentityEmail.Entities;

namespace MyAcademy_IdentityEmail.Models
{
    public record MessageSearchViewModel(string Query, string Email, IReadOnlyList<Message> Messages);
}
