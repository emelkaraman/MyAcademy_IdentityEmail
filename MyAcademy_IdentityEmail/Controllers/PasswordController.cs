using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using MyAcademy_IdentityEmail.Entities;
using MyAcademy_IdentityEmail.Models;
using MyAcademy_IdentityEmail.Services;

namespace MyAcademy_IdentityEmail.Controllers
{
    [AllowAnonymous]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class PasswordController(
        UserManager<AppUser> userManager,
        SmtpMailService mail,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<PasswordController> logger) : Controller
    {
        [HttpGet]
        public IActionResult Forgot() => View();

        // Aynı yanıtı vermek, formun kayıtlı e-posta adreslerini ele vermesini önler.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("PasswordReset")]
        public async Task<IActionResult> Forgot(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await userManager.FindByEmailAsync(model.Email.Trim());
            if (user?.Email is { } email && user.EmailConfirmed)
            {
                var origin = GetPublicOrigin();
                if (origin is not null)
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(user);
                    var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                    var path = Url.Action(nameof(Reset), values: new { userId = user.Id, token = encodedToken });
                    if (path is not null)
                    {
                        var link = new Uri(origin, path);
                        await mail.SendAsync(email, "Postane şifre sıfırlama",
                            $"Yeni şifreni belirlemek için bağlantıyı aç:\n{link}\n\nBu isteği sen yapmadıysan e-postayı yok sayabilirsin.",
                            HttpContext.RequestAborted);
                    }
                }
                else
                {
                    logger.LogWarning("Şifre sıfırlama için Smtp:PublicBaseUrl ayarı gerekli.");
                }
            }

            TempData["PasswordStatus"] = "E-posta adresi doğrulanmış bir hesaba aitse sıfırlama bağlantısı gönderilecek.";
            return RedirectToAction(nameof(Forgot));
        }

        // Canlı ortamda bağlantı, yapılandırılan güvenilir adresten üretilecek.
        private Uri? GetPublicOrigin()
        {
            if (Uri.TryCreate(configuration["Smtp:PublicBaseUrl"], UriKind.Absolute, out var configured) &&
                configured.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(configured.UserInfo))
            {
                return configured;
            }

            if (environment.IsDevelopment() &&
                Uri.TryCreate($"{Request.Scheme}://{Request.Host}", UriKind.Absolute, out var local) &&
                local.IsLoopback && string.IsNullOrEmpty(local.UserInfo))
            {
                return local;
            }

            return null;
        }

        [HttpGet]
        public IActionResult Reset(string? userId, string? token)
        {
            Response.Headers["Referrer-Policy"] = "no-referrer";
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
                return RedirectToAction(nameof(Forgot));

            return View(new ResetPasswordViewModel { UserId = userId, Token = token });
        }

        // Identity tokenın hesabını, süresini ve geçerliliğini denetler; uygulama tokenı saklamaz.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("PasswordReset")]
        public async Task<IActionResult> Reset(ResetPasswordViewModel model)
        {
            Response.Headers["Referrer-Policy"] = "no-referrer";
            if (!ModelState.IsValid) return View(model);

            string token;
            try
            {
                token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token));
            }
            catch (FormatException)
            {
                ModelState.AddModelError(string.Empty, "Sıfırlama bağlantısı geçersiz. Yeni bir bağlantı iste.");
                return View(model);
            }

            var user = await userManager.FindByIdAsync(model.UserId);
            if (user?.EmailConfirmed != true)
            {
                ModelState.AddModelError(string.Empty, "Sıfırlama bağlantısı geçersiz. Yeni bir bağlantı iste.");
                return View(model);
            }

            var result = await userManager.ResetPasswordAsync(user, token, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, IdentityMessages.Describe(error));
                return View(model);
            }

            // Şifre sıfırlamak, eski başarısız girişlerden kalan kilidi de kaldırır.
            if (await userManager.GetLockoutEnabledAsync(user))
            {
                await userManager.SetLockoutEndDateAsync(user, null);
                await userManager.ResetAccessFailedCountAsync(user);
            }
            TempData["PasswordStatus"] = "Şifren güncellendi. Yeni şifrenle giriş yapabilirsin.";
            return RedirectToAction("SignIn", "Login");
        }
    }
}
