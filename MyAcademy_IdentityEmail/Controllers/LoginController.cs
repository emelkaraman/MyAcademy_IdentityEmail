using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using MyAcademy_IdentityEmail.Entities;
using MyAcademy_IdentityEmail.Models;

namespace MyAcademy_IdentityEmail.Controllers
{
    public class LoginController : Controller
    {
        private const string RememberedUsernameCookie = "Postane.RememberedUsername";
        private readonly SignInManager<AppUser> _signInManager;

        public LoginController(SignInManager<AppUser> signInManager)
        {
            _signInManager = signInManager;
        }

        [HttpGet]
        [AllowAnonymous]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult SignIn()
        {
            var username = Request.Cookies[RememberedUsernameCookie];
            return View(new UserLoginViewModel
            {
                Username = username ?? string.Empty,
                RememberMe = !string.IsNullOrEmpty(username)
            });
        }

        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting("SignIn")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignIn(UserLoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userManager = _signInManager.UserManager;
            var user = await userManager.FindByNameAsync(model.Username);
            if (user is not null)
            {
                var result = await _signInManager.PasswordSignInAsync(
                    user, model.Password, isPersistent: model.RememberMe, lockoutOnFailure: true);
                if (result.Succeeded)
                {
                    if (model.RememberMe)
                    {
                        // Kullanıcı adı tercihi oturum çerezinden ayrıdır ve çıkışta korunur.
                        Response.Cookies.Append(RememberedUsernameCookie, user.UserName ?? model.Username, new CookieOptions
                        {
                            HttpOnly = true,
                            Secure = Request.IsHttps,
                            SameSite = SameSiteMode.Lax,
                            MaxAge = TimeSpan.FromDays(30)
                        });
                    }
                    else
                    {
                        Response.Cookies.Delete(RememberedUsernameCookie);
                    }

                    return RedirectToAction("Inbox", "Message");
                }

                if (result.IsNotAllowed && !user.EmailConfirmed &&
                    !await userManager.IsLockedOutAsync(user))
                {
                    // Identity checks email confirmation before it checks or counts passwords.
                    if (await userManager.CheckPasswordAsync(user, model.Password))
                    {
                        if (!await userManager.IsLockedOutAsync(user))
                        {
                            if (await userManager.GetAccessFailedCountAsync(user) > 0)
                            {
                                await userManager.ResetAccessFailedCountAsync(user);
                            }

                            TempData["VerificationNotice"] = "Giriş yapmak için önce e-posta adresini doğrula. Kodun süresi dolduysa yeni kod isteyebilirsin.";
                            return RedirectToAction("VerifyCode", "Register", new { userId = user.Id });
                        }
                    }
                    else if (await userManager.GetLockoutEnabledAsync(user))
                    {
                        await userManager.AccessFailedAsync(user);
                    }
                }

                var lockoutEnd = await userManager.GetLockoutEndDateAsync(user);
                if (lockoutEnd is { } end && await userManager.IsLockedOutAsync(user))
                {
                    var seconds = Math.Max(1, (int)Math.Ceiling((end - DateTimeOffset.UtcNow).TotalSeconds));
                    var remaining = TimeSpan.FromSeconds(seconds);
                    ModelState.AddModelError(string.Empty,
                        $"Çok fazla hatalı giriş denemesi yaptın. {(int)remaining.TotalMinutes} dakika {remaining.Seconds} saniye sonra tekrar dene.");
                    return View(model);
                }
            }

            ModelState.AddModelError(string.Empty, "Kullanıcı adı veya şifre hatalı.");
            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(SignIn));
        }
    }
}
