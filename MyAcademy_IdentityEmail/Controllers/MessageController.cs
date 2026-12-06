using Microsoft.AspNetCore.Mvc;
using MyAcademy_IdentityEmail.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyAcademy_IdentityEmail.Entities;
using MyAcademy_IdentityEmail.Models;

namespace MyAcademy_IdentityEmail.Controllers
{
    public partial class MessageController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public MessageController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Search(string? q)
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrWhiteSpace(user?.Email))
            {
                return Forbid();
            }

            var query = q?.Trim() ?? string.Empty;
            var messages = new List<Message>();
            if (query.Length > 0)
            {
                messages = await FilterMessages(_context.VisibleMessages(user.Id, user.Email).AsNoTracking(), query)
                    .OrderByDescending(message => message.SendDate)
                    .ToListAsync();
            }

            return View(new MessageSearchViewModel(query, user.Email, messages));
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Inbox(string? q, bool unreadOnly = false)
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrWhiteSpace(user?.Email))
            {
                return Forbid();
            }
            var query = q?.Trim() ?? string.Empty;
            var inbox = _context.VisibleMessages(user.Id, user.Email).Where(m => m.ReceiverEmail == user.Email);
            var total = await inbox.CountAsync();
            var unread = await inbox.CountAsync(m => !m.IsRead);
            var filtered = FilterMessages(unreadOnly ? inbox.Where(m => !m.IsRead) : inbox, query);
            var items = await WithMailboxState(filtered.AsNoTracking(), user.Id).ToListAsync();
            return View(new MailboxFolderViewModel("Gelen Kutusu", nameof(Inbox), items,
                Query: query, UnreadOnly: unreadOnly, Total: total, Unread: unread));
        }
        [Authorize]
        [HttpGet]
        // Detay sorgusu URL'deki numarayı hem sahiplikle hem de kutu görünürlüğüyle sınırlar.
        public async Task<IActionResult> MessageDetail(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrWhiteSpace(user?.Email))
            {
                return Forbid();
            }

            var message = await _context.VisibleMessages(user.Id, user.Email)
                .FirstOrDefaultAsync(m => m.MessageID == id);
            if (message is null)
            {
                return NotFound();
            }

            var isRecipient = string.Equals(message.ReceiverEmail, user.Email, StringComparison.OrdinalIgnoreCase);
            if (isRecipient && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }

            var sender = await _userManager.FindByEmailAsync(message.SenderEmail);
            var state = await _context.MailboxStates.FindAsync(user.Id, id);
            return View(new MessageDetailViewModel(message, isRecipient,
                sender is null ? null : $"{sender.Name} {sender.Surname}".Trim(), state?.Label, state?.IsStarred == true));
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Sendbox(string? q)
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrWhiteSpace(user?.Email))
            {
                return Forbid();
            }

            var query = q?.Trim() ?? string.Empty;
            var sent = _context.VisibleMessages(user.Id, user.Email).Where(m => m.SenderEmail == user.Email);
            var items = await WithMailboxState(FilterMessages(sent.AsNoTracking(), query), user.Id).ToListAsync();
            return View(new MailboxFolderViewModel("Gönderilenler", nameof(Sendbox), items, Query: query));
        }
        [Authorize]
        [HttpGet]
        // Yeni mesaj, taslak, yanıt ve iletme işlemleri aynı formu kullanır.
        public async Task<IActionResult> CreateMessage(int? sourceId, string? mode, int? draftId)
        {
            if (draftId.HasValue)
            {
                var userId = _userManager.GetUserId(User);
                var draft = await _context.MessageDrafts.AsNoTracking()
                    .SingleOrDefaultAsync(item => item.Id == draftId && item.UserId == userId);
                if (draft is null) return NotFound();
                return View(new CreateMessageViewModel
                {
                    DraftId = draft.Id,
                    DraftVersion = Convert.ToBase64String(draft.Version),
                    ReceiverEmail = draft.ReceiverEmail,
                    Subject = draft.Subject,
                    MessageDetail = draft.MessageDetail
                });
            }

            if (sourceId is null)
            {
                return View(new CreateMessageViewModel());
            }

            if (mode is not ("reply" or "forward"))
            {
                return BadRequest();
            }

            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrWhiteSpace(user?.Email))
            {
                return Forbid();
            }

            var source = await _context.VisibleMessages(user.Id, user.Email).AsNoTracking()
                .FirstOrDefaultAsync(m => m.MessageID == sourceId);
            if (source is null)
            {
                return NotFound();
            }

            bool isReply = mode == "reply";
            var prefix = isReply ? "Ynt: " : "İlt: ";
            var subject = source.Subject ?? string.Empty;
            var otherEmail = string.Equals(source.ReceiverEmail, user.Email, StringComparison.OrdinalIgnoreCase)
                ? source.SenderEmail : source.ReceiverEmail;

            return View(new CreateMessageViewModel
            {
                ReceiverEmail = isReply ? otherEmail : string.Empty,
                Subject = subject.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? subject : prefix + subject,
                MessageDetail = isReply ? string.Empty :
                    $"\n\n--- İletilen mesaj ---\nGönderen: {source.SenderEmail}\nAlıcı: {source.ReceiverEmail}\nKonu: {subject}\n\n{source.MessageDetail}"
            });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Formdan çıkıştaki ön kontrol yalnızca adresin varlığını döndürür.
        public async Task<IActionResult> CheckReceiver(string? email)
        {
            email = email?.Trim();
            if (string.IsNullOrWhiteSpace(email) ||
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            {
                return BadRequest();
            }

            var receiver = await _userManager.FindByEmailAsync(email);
            return Json(new { exists = receiver is not null });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMessage(CreateMessageViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var receiver = await _userManager.FindByEmailAsync(model.ReceiverEmail.Trim());

            if (string.IsNullOrWhiteSpace(receiver?.Email))
            {
                ModelState.AddModelError(
                    nameof(CreateMessageViewModel.ReceiverEmail),
                    "Bu e-posta adresine kayıtlı kullanıcı bulunamadı.");

                return View(model);
            }
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrWhiteSpace(user?.Email))
            {
                return Forbid();
            }

            // Taslağı kaldırma ve mesajı gönderme aynı SaveChanges işleminin parçasıdır.
            if (model.DraftId.HasValue)
            {
                var draft = await _context.MessageDrafts.SingleOrDefaultAsync(item =>
                    item.Id == model.DraftId && item.UserId == user.Id);
                if (draft is null) return NotFound();
                if (model.DraftVersion != Convert.ToBase64String(draft.Version)) return DraftWasChanged();
                _context.MessageDrafts.Remove(draft);
            }

            _context.Messages.Add(new Message
            {
                ReceiverEmail = receiver.Email,
                Subject = model.Subject.Trim(),
                MessageDetail = model.MessageDetail,
                SenderEmail = user.Email,
                SendDate = DateTime.Now,
                IsRead = false
            });
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException) when (model.DraftId.HasValue)
            {
                return DraftWasChanged();
            }

            TempData["MailboxStatus"] = "Mesaj gönderildi.";
            return RedirectToAction(nameof(Sendbox));
        }
    }
}
