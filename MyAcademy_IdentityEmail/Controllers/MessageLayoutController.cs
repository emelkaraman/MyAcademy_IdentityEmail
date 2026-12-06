using Microsoft.AspNetCore.Mvc;

namespace MyAcademy_IdentityEmail.Controllers
{
    public class MessageLayoutController : Controller
    {
        [Microsoft.AspNetCore.Authorization.Authorize]
        public IActionResult Index()
        {
            return RedirectToAction("Inbox", "Message");
        }
    }
}
