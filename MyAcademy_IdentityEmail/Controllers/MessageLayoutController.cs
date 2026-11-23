using Microsoft.AspNetCore.Mvc;

namespace MyAcademy_IdentityEmail.Controllers
{
    public class MessageLayoutController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
