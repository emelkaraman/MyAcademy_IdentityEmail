using MailKit;
using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using MyAcademy_IdentityEmail.Entities;
using MyAcademy_IdentityEmail.Models;
using MailKit.Security;
using System.Security.Cryptography;

namespace MyAcademy_IdentityEmail.Controllers
{
    public class RegisterController : Controller
    {
        private const int VerificationCodeLifetimeMinutes = 5;
        private static readonly TimeSpan ResendDelay = TimeSpan.FromSeconds(60);
        private const string DuplicateEmailMessage = "Bu e-posta adresi zaten kullanılıyor.";
        private readonly UserManager<AppUser> _userManager;
        private readonly IConfiguration _configuration;


        public RegisterController(UserManager<AppUser> userManager, IConfiguration configuration)
        {
            _userManager = userManager;
            _configuration = configuration;
        }

        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost]
        public async Task<ActionResult> SignUp(UserRegisterViewModel userRegisterViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(userRegisterViewModel);
            }

            var email = userRegisterViewModel.Email.Trim();
            var normalizedEmail = _userManager.NormalizeEmail(email);
            if (await _userManager.Users.AnyAsync(user => user.NormalizedEmail == normalizedEmail))
            {
                ModelState.AddModelError(nameof(UserRegisterViewModel.Email), DuplicateEmailMessage);
                return View(userRegisterViewModel);
            }

            int validationCode = RandomNumberGenerator.GetInt32(100000, 1000000);
            AppUser appUser=new AppUser()
            {
                Name = userRegisterViewModel.Name,
                Surname = userRegisterViewModel.Surname,
                Email = email,
                UserName = userRegisterViewModel.UserName,
                ValidCode = validationCode,
                ValidCodeExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(VerificationCodeLifetimeMinutes)
            };


            IdentityResult result;
            try
            {
                result = await _userManager.CreateAsync(appUser, userRegisterViewModel.Password);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 } sqlException
                && sqlException.Message.Contains("'EmailIndex'", StringComparison.Ordinal))
            {
                ModelState.AddModelError(nameof(UserRegisterViewModel.Email), DuplicateEmailMessage);
                return View(userRegisterViewModel);
            }

            if (result.Succeeded)
            {
                await SendVerificationCodeAsync(appUser, validationCode);

                return RedirectToAction(nameof(VerifyCode), new { userId = appUser.Id });
            }
            foreach (var error in result.Errors)
            {
                if (error.Code == nameof(IdentityErrorDescriber.DuplicateEmail))
                {
                    ModelState.AddModelError(nameof(UserRegisterViewModel.Email), DuplicateEmailMessage);
                }
                else
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(userRegisterViewModel);
        }

        [HttpGet]
        public IActionResult VerifyCode(string userId)
        {
            return View(new VerifyCodeViewModel { UserId = userId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("VerifyRegistrationCode")]
        public async Task<IActionResult> ResendCode(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest();
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user is null || user.EmailConfirmed)
            {
                return RedirectToAction("SignIn", "Login");
            }

            var now = DateTimeOffset.UtcNow;
            var nextSendAt = user.ValidCodeExpiresAtUtc?
                .AddMinutes(-VerificationCodeLifetimeMinutes)
                .Add(ResendDelay);
            if (nextSendAt is { } allowedAt && allowedAt > now)
            {
                var seconds = (int)Math.Ceiling((allowedAt - now).TotalSeconds);
                TempData["VerificationError"] = $"Yeni kod istemek için {seconds} saniye bekle.";
                return RedirectToAction(nameof(VerifyCode), new { userId });
            }

            int code;
            do
            {
                code = RandomNumberGenerator.GetInt32(100000, 1000000);
            } while (code == user.ValidCode);

            user.ValidCode = code;
            user.ValidCodeExpiresAtUtc = now.AddMinutes(VerificationCodeLifetimeMinutes);
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                TempData["VerificationError"] = "Yeni kod oluşturulamadı. Lütfen tekrar dene.";
            }
            else if (await SendVerificationCodeAsync(user, code))
            {
                TempData["VerificationStatus"] = "Yeni doğrulama kodu e-posta adresine gönderildi.";
            }

            return RedirectToAction(nameof(VerifyCode), new { userId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("VerifyRegistrationCode")]
        public async Task<IActionResult> VerifyCode(VerifyCodeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user?.ValidCode is null ||
                user.ValidCodeExpiresAtUtc is null ||
                user.ValidCodeExpiresAtUtc <= DateTimeOffset.UtcNow ||
                user.ValidCode.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) != model.Code)
            {
                ModelState.AddModelError(string.Empty, "Doğrulama kodu geçersiz veya süresi dolmuş.");
                return View(model);
            }

            user.EmailConfirmed = true;
            user.ValidCode = null;
            user.ValidCodeExpiresAtUtc = null;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Doğrulama tamamlanamadı. Lütfen tekrar deneyin.");
                return View(model);
            }

            return RedirectToAction("SignIn", "Login");
        }

        private async Task<bool> SendVerificationCodeAsync(AppUser user, int code)
        {
            var sender = _configuration["Smtp:Email"];
            var host = _configuration["Smtp:Host"];
            var password = _configuration["Smtp:Password"];
            if (string.IsNullOrWhiteSpace(sender) || string.IsNullOrWhiteSpace(host) ||
                string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(user.Email) ||
                !int.TryParse(_configuration["Smtp:Port"], out var port) || port is < 1 or > 65535)
            {
                TempData["VerificationError"] = "Doğrulama e-postası gönderilemedi. Bir dakika sonra tekrar dene.";
                return false;
            }

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Identity Postane", sender));
            message.To.Add(new MailboxAddress($"{user.Name} {user.Surname}", user.Email));
            message.Subject = "Doğrulama Kodu";
            message.Body = new TextPart("plain")
            {
                Text = $"Doğrulama kodunuz: {code}. Bu kod {VerificationCodeLifetimeMinutes} dakika geçerlidir."
            };

            try
            {
                using var smtpClient = new SmtpClient();
                await smtpClient.ConnectAsync(host, port, SecureSocketOptions.StartTls);
                await smtpClient.AuthenticateAsync(sender, password);
                await smtpClient.SendAsync(message);
                return true;
            }
            catch (Exception exception) when (exception is IOException or System.Net.Sockets.SocketException
                or MailKit.Security.AuthenticationException or SslHandshakeException or SmtpCommandException)
            {
                TempData["VerificationError"] = "Doğrulama e-postası gönderilemedi. Bir dakika sonra tekrar dene.";
                return false;
            }
        }
    }
}
