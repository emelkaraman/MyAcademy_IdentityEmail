using Microsoft.AspNetCore.Identity;

namespace MyAcademy_IdentityEmail.Entities
{
    public class AppUser:IdentityUser
    {
        public string Name { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public byte[]? ProfilePhoto { get; set; }
        public string? ProfilePhotoType { get; set; }
        public string? Description { get; set; }
        public int? ValidCode { get; set; }
        public DateTimeOffset? ValidCodeExpiresAtUtc { get; set; }
    }
}
