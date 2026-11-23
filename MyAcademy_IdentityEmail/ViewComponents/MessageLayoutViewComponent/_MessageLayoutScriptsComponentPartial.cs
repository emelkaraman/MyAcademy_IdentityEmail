using Microsoft.AspNetCore.Mvc;

namespace MyAcademy_IdentityEmail.ViewComponents.MessageLayoutViewComponent
{
    public class _MessageLayoutScriptsComponentPartial:ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}
