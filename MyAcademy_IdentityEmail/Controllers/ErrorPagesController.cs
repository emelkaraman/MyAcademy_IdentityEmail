using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MyAcademy_IdentityEmail.Controllers
{
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class ErrorPagesController : Controller
    {
        public IActionResult Page401() => RenderStatus(401);
        public IActionResult Page403() => RenderStatus(403);
        public IActionResult Page404() => RenderStatus(404);
        public IActionResult Page500() => RenderStatus(500);

        // Status middleware isteği yeniden yürütür; sayfa özgün HTTP kodunu korur.
        public IActionResult Status(int id) => RenderStatus(id is >= 400 and <= 599 ? id : 404);

        private IActionResult RenderStatus(int code)
        {
            Response.StatusCode = code;
            return code == 404 ? View("Page404") : View("Status", code);
        }
    }
}
