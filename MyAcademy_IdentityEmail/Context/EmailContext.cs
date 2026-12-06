
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MyAcademy_IdentityEmail.Entities;

namespace MyAcademy_IdentityEmail.Context
{
    public class EmailContext : IdentityDbContext<AppUser>
    {
        public EmailContext(DbContextOptions<EmailContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<MailboxState> MailboxStates { get; set; }
        public DbSet<MessageDraft> MessageDrafts { get; set; }

        // Bu filtre, gizlenen bir mesajı URL üzerinden doğrudan açmayı da önler.
        public IQueryable<Message> VisibleMessages(string userId, string email) => Messages
            .Where(message => (message.ReceiverEmail == email || message.SenderEmail == email) &&
                !MailboxStates.Any(state => state.UserId == userId && state.MessageId == message.MessageID &&
                    (state.IsTrashed || state.IsRemoved)));

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<AppUser>()
                .HasIndex(user => user.NormalizedEmail)
                .IsUnique();

            builder.Entity<MailboxState>(state =>
            {
                state.HasKey(item => new { item.UserId, item.MessageId });
                state.HasOne<AppUser>().WithMany().HasForeignKey(item => item.UserId);
                state.HasOne<Message>().WithMany().HasForeignKey(item => item.MessageId);
            });
            builder.Entity<MessageDraft>(draft =>
            {
                draft.HasOne<AppUser>().WithMany().HasForeignKey(item => item.UserId);
                draft.Property(item => item.Version).IsRowVersion();
            });
        }
    }
}
