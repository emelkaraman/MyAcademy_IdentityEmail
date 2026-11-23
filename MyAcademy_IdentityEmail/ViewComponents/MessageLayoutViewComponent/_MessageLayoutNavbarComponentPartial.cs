using Microsoft.AspNetCore.Mvc;

namespace MyAcademy_IdentityEmail.ViewComponents.MessageLayoutViewComponent
{
    public class _MessageLayoutNavbarComponentPartial:ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}
