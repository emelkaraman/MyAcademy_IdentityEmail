using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyAcademy_IdentityEmail.Context;
using MyAcademy_IdentityEmail.Entities;
using MyAcademy_IdentityEmail.Models;

namespace MyAcademy_IdentityEmail.ViewComponents.MessageLayoutViewComponent
{
    public class _MessageLayoutSidebarComponentPartial(
        UserManager<AppUser> userManager, EmailContext context) : ViewComponent
    {
        // Menüdeki tüm sayaçlar her sayfada aynı kullanıcı filtrelerini kullanır.
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await userManager.GetUserAsync(HttpContext.User);
            if (string.IsNullOrWhiteSpace(user?.Email))
                return View(new MailboxNavigationViewModel(0, 0, 0, 0));

            var visible = context.VisibleMessages(user.Id, user.Email);
            var states = context.MailboxStates.Where(state => state.UserId == user.Id && !state.IsRemoved);
            return View(new MailboxNavigationViewModel(
                await visible.CountAsync(message => message.ReceiverEmail == user.Email && !message.IsRead),
                await visible.CountAsync(message => states.Any(state => state.MessageId == message.MessageID && state.IsStarred)),
                await context.MessageDrafts.CountAsync(draft => draft.UserId == user.Id),
                await states.CountAsync(state => state.IsTrashed)));
        }
    }
}
