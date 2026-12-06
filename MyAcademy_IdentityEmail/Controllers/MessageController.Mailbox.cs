using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MyAcademy_IdentityEmail.Entities;
using MyAcademy_IdentityEmail.Models;

namespace MyAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public partial class MessageController
    {
        // Yıldız ve etiket sütunları oturumdaki hesabın posta kutusu durumundan okunur.
        private IQueryable<MailboxItem> WithMailboxState(
            IQueryable<Message> messages, string userId, bool starredOnly = false, MailLabel? label = null) =>
            from message in messages
            join state in _context.MailboxStates.Where(item => item.UserId == userId)
                on message.MessageID equals state.MessageId into states
            from state in states.DefaultIfEmpty()
            where (!starredOnly || (state != null && state.IsStarred)) &&
                (!label.HasValue || (state != null && state.Label == label))
            orderby message.SendDate descending, message.MessageID descending
            select new MailboxItem(message, state != null && state.IsStarred, state == null ? null : state.Label,
                _context.Users.Where(user => user.Email == message.SenderEmail)
                    .Select(user => user.Name + " " + user.Surname).FirstOrDefault());

        // Arama, önceden hesap erişimiyle sınırlandırılmış sorguya uygulanır.
        private IQueryable<Message> FilterMessages(IQueryable<Message> messages, string query)
        {
            if (query.Length == 0) return messages;
            return messages.Where(message => message.Subject.Contains(query) || message.MessageDetail.Contains(query) ||
                message.SenderEmail.Contains(query) || message.ReceiverEmail.Contains(query) ||
                _context.Users.Any(user => (user.Email == message.SenderEmail || user.Email == message.ReceiverEmail) &&
                    (user.Name + " " + user.Surname).Contains(query)));
        }

        // Herkese açık mesaj numaraları yerine, yalnızca kullanıcının alıcı olduğu kayıtlar güncellenir.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetRead(int[] ids, bool isRead)
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrEmpty(user?.Email)) return Forbid();

            if (ids.Length > 0)
            {
                await _context.VisibleMessages(user.Id, user.Email)
                    .Where(message => message.ReceiverEmail == user.Email && ids.Contains(message.MessageID))
                    .ExecuteUpdateAsync(update => update.SetProperty(message => message.IsRead, isRead));
            }

            return RedirectToAction(nameof(Inbox));
        }

        [HttpGet]
        public Task<IActionResult> Starred() => FolderAsync(nameof(Starred), "Yıldızlı Mesajlar");

        [HttpGet]
        public Task<IActionResult> Trash() => FolderAsync(nameof(Trash), "Çöp Kutusu");

        [HttpGet]
        public Task<IActionResult> Label(MailLabel label)
        {
            if (!ModelState.IsValid || !Enum.IsDefined(label))
                return Task.FromResult<IActionResult>(BadRequest());

            var title = label switch
            {
                MailLabel.Work => "İş",
                MailLabel.Personal => "Kişisel",
                MailLabel.Important => "Önemli",
                MailLabel.Education => "Eğitim",
                MailLabel.Finance => "Finans",
                _ => "Diğer"
            };
            return FolderAsync(nameof(Label), title, label);
        }

        // Çöp kutusu yalnızca bu hesaba ait silme kayıtlarını, diğer klasörler görünür mesajları kullanır.
        private async Task<IActionResult> FolderAsync(string action, string title, MailLabel? label = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrEmpty(user?.Email)) return Forbid();

            var messages = action == nameof(Trash)
                ? _context.Messages.Where(message =>
                    (message.ReceiverEmail == user.Email || message.SenderEmail == user.Email) &&
                    _context.MailboxStates.Any(state => state.UserId == user.Id &&
                        state.MessageId == message.MessageID && state.IsTrashed && !state.IsRemoved))
                : _context.VisibleMessages(user.Id, user.Email);

            var results = await WithMailboxState(messages.AsNoTracking(), user.Id, action == nameof(Starred), label)
                .ToListAsync();
            return View("Folder", new MailboxFolderViewModel(title, action, results, label));
        }

        // Bir kullanıcının silme işlemi diğer kullanıcının mesaj kutusunu değiştirmez.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateMailbox(int[] ids, string operation, MailLabel? label, string? folder, MailLabel? folderLabel)
        {
            if (!ModelState.IsValid || (label.HasValue && !Enum.IsDefined(label.Value)) ||
                operation is not ("star" or "unstar" or "trash" or "restore" or "remove" or "label"))
                return BadRequest();

            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrEmpty(user?.Email)) return Forbid();

            var ownedIds = await _context.Messages
                .Where(message => ids.Contains(message.MessageID) &&
                    (message.ReceiverEmail == user.Email || message.SenderEmail == user.Email))
                .Select(message => message.MessageID).ToListAsync();

            foreach (var id in ownedIds)
            {
                await UpdateMailboxStateAsync(user.Id, id, operation, label);
                if (operation == "remove")
                    await PurgeWhenBothCopiesAreRemovedAsync(id);
            }

            if (folder == nameof(Label) && folderLabel.HasValue && Enum.IsDefined(folderLabel.Value))
                return RedirectToAction(nameof(Label), new { label = (int)folderLabel.Value });

            return RedirectToAction(folder switch
            {
                nameof(Sendbox) => nameof(Sendbox),
                nameof(Starred) => nameof(Starred),
                nameof(Trash) => nameof(Trash),
                _ => nameof(Inbox)
            });
        }

        // İki taraf da kalıcı silmişse ortak gövde artık kimseye görünmez ve fiziksel olarak silinebilir.
        private Task<int> PurgeWhenBothCopiesAreRemovedAsync(int messageId)
        {
            var removedCopies =
                from state in _context.MailboxStates
                join user in _context.Users on state.UserId equals user.Id
                where state.IsRemoved
                select new { state.MessageId, user.Email };

            return _context.Messages
                .Where(message => message.MessageID == messageId &&
                    removedCopies.Any(copy => copy.MessageId == messageId && copy.Email == message.SenderEmail) &&
                    removedCopies.Any(copy => copy.MessageId == messageId && copy.Email == message.ReceiverEmail))
                .ExecuteDeleteAsync();
        }

        // Aynı mesaj için eşzamanlı ilk güncelleme olursa benzersiz anahtar ikinci satırı engeller.
        private async Task UpdateMailboxStateAsync(string userId, int id, string operation, MailLabel? label)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                var state = await _context.MailboxStates.FindAsync(userId, id);
                if (state?.IsRemoved == true) return;
                if (operation is "restore" or "remove")
                {
                    if (state?.IsTrashed != true) return;
                }
                else if (state?.IsTrashed == true)
                {
                    return;
                }

                var isNew = state is null;
                state ??= new MailboxState { UserId = userId, MessageId = id };
                switch (operation)
                {
                    case "star": state.IsStarred = true; break;
                    case "unstar": state.IsStarred = false; break;
                    case "trash": state.IsTrashed = true; break;
                    case "restore": state.IsTrashed = false; break;
                    case "remove":
                        state.IsTrashed = false;
                        state.IsRemoved = true;
                        state.IsStarred = false;
                        state.Label = null;
                        break;
                    case "label": state.Label = label; break;
                }

                if (isNew) _context.MailboxStates.Add(state);

                try
                {
                    await _context.SaveChangesAsync();
                    return;
                }
                catch (DbUpdateException exception) when (isNew && attempt == 0 &&
                    exception.InnerException is SqlException { Number: 2601 or 2627 })
                {
                    _context.Entry(state).State = EntityState.Detached;
                }
            }
        }

        [HttpGet]
        public async Task<IActionResult> Drafts()
        {
            var userId = _userManager.GetUserId(User);
            var drafts = await _context.MessageDrafts.AsNoTracking().Where(draft => draft.UserId == userId)
                .OrderByDescending(draft => draft.UpdatedAt).ToListAsync();
            return View(drafts);
        }

        // Eksik alanlar taslak için geçerlidir; zorunlu alanlar yalnızca gönderimde denetlenir.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDraft(CreateMessageViewModel model)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null) return Forbid();

            var draft = new MessageDraft { UserId = userId };
            if (model.DraftId.HasValue)
            {
                var existing = await _context.MessageDrafts.SingleOrDefaultAsync(item =>
                    item.Id == model.DraftId && item.UserId == userId);
                if (existing is null) return NotFound();
                if (model.DraftVersion != Convert.ToBase64String(existing.Version)) return DraftWasChanged();
                draft = existing;
            }
            else
            {
                _context.MessageDrafts.Add(draft);
            }

            draft.ReceiverEmail = model.ReceiverEmail?.Trim() ?? string.Empty;
            draft.Subject = model.Subject?.Trim() ?? string.Empty;
            draft.MessageDetail = model.MessageDetail ?? string.Empty;
            draft.UpdatedAt = DateTime.UtcNow;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return DraftWasChanged();
            }
            TempData["MailboxStatus"] = "Taslak kaydedildi.";
            return RedirectToAction(nameof(Drafts));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDraft(int id)
        {
            var userId = _userManager.GetUserId(User);
            var removed = await _context.MessageDrafts.Where(item => item.Id == id && item.UserId == userId)
                .ExecuteDeleteAsync();
            if (removed == 0) return NotFound();
            TempData["MailboxStatus"] = "Taslak silindi.";
            return RedirectToAction(nameof(Drafts));
        }

        private IActionResult DraftWasChanged()
        {
            TempData["MailboxStatus"] = "Taslak başka bir işlemde değişti. Güncel listeyi kontrol edin.";
            return RedirectToAction(nameof(Drafts));
        }

        // Son yedi takvim gününde boş günleri de sıfırla doldurarak grafiğe gönderir.
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrEmpty(user?.Email)) return Forbid();

            var messages = _context.VisibleMessages(user.Id, user.Email);
            var inbox = messages.Where(message => message.ReceiverEmail == user.Email);
            var sent = messages.Where(message => message.SenderEmail == user.Email);
            // Halka grafiğinin iki dilimi, aynı sorgudaki toplam ve okunmamış sayısından hesaplanır.
            var inboxCounts = await inbox.GroupBy(_ => 1).Select(group => new
            {
                Total = group.Count(),
                Unread = group.Count(message => !message.IsRead)
            }).FirstOrDefaultAsync();
            var states = _context.MailboxStates.Where(state => state.UserId == user.Id && !state.IsRemoved);
            var firstDay = DateTime.Today.AddDays(-6);
            var tomorrow = DateTime.Today.AddDays(1);
            var daily = await messages.Where(message => message.SendDate >= firstDay && message.SendDate < tomorrow)
                .GroupBy(message => message.SendDate.Date)
                .Select(day => new
                {
                    Date = day.Key,
                    Received = day.Count(message => message.ReceiverEmail == user.Email),
                    Sent = day.Count(message => message.SenderEmail == user.Email)
                })
                .ToDictionaryAsync(day => day.Date);
            var days = Enumerable.Range(0, 7).Select(offset => firstDay.AddDays(offset)).ToArray();

            return View(new DashboardViewModel(
                inboxCounts?.Total ?? 0, await sent.CountAsync(), inboxCounts?.Unread ?? 0,
                await messages.CountAsync(message => states.Any(state => state.MessageId == message.MessageID && state.IsStarred)),
                await _context.MessageDrafts.CountAsync(draft => draft.UserId == user.Id),
                await states.CountAsync(state => state.IsTrashed),
                days.Select(day => day.ToString("dd.MM")).ToArray(),
                days.Select(day => daily.TryGetValue(day, out var counts) ? counts.Received : 0).ToArray(),
                days.Select(day => daily.TryGetValue(day, out var counts) ? counts.Sent : 0).ToArray()));
        }
    }
}
