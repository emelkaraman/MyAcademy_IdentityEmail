using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyAcademy_IdentityEmail.Entities;

namespace MyAcademy_IdentityEmail.ViewComponents.MessageLayoutViewComponent
{
    public class _MessageLayoutNavbarComponentPartial(UserManager<AppUser> userManager) : ViewComponent
    {
        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await userManager.GetUserAsync(HttpContext.User);
            return View(user);
        }
    }
}
