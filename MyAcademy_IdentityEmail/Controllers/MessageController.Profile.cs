using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyAcademy_IdentityEmail.Entities;
using MyAcademy_IdentityEmail.Models;

namespace MyAcademy_IdentityEmail.Controllers
{
    public partial class MessageController
    {
        private const int MaxPhotoBytes = 1024 * 1024;

        // Profil işlemleri formdaki kullanıcı bilgileri yerine oturumdaki hesabı hedefler.
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            return user is null ? Forbid() : View(new ProfileViewModel
            {
                Name = user.Name,
                Surname = user.Surname,
                UserName = user.UserName,
                Email = user.Email,
                PhotoUrl = GetProfilePhotoUrl(user)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxPhotoBytes + 65536)]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return Forbid();
            model.UserName = user.UserName;
            model.Email = user.Email;
            model.PhotoUrl = GetProfilePhotoUrl(user);
            if (!ModelState.IsValid) return View(model);

            if (model.Photo is not null)
            {
                var photo = await ReadProfilePhotoAsync(model.Photo, HttpContext.RequestAborted);
                if (photo is null)
                {
                    ModelState.AddModelError(nameof(model.Photo), "En fazla 1 MB boyutunda PNG, JPEG veya WebP yükle.");
                    return View(model);
                }

                user.ProfilePhoto = photo.Value.Bytes;
                user.ProfilePhotoType = photo.Value.ContentType;
            }

            user.Name = model.Name.Trim();
            user.Surname = model.Surname.Trim();
            var updated = await _userManager.UpdateAsync(user);
            if (!updated.Succeeded)
            {
                AddIdentityErrors(updated);
                return View(model);
            }

            TempData["MailboxStatus"] = "Profil güncellendi.";
            return RedirectToAction(nameof(Profile));
        }

        // Form hatası olsa da profilde kayıtlı fotoğraf ve hesap bilgileri gösterilir.
        private string? GetProfilePhotoUrl(AppUser user) =>
            user.ProfilePhoto is { Length: > 0 } ? Url.Action(nameof(ProfilePhoto)) : user.ImageUrl;

        // Dosya adı ve tarayıcının bildirdiği MIME türü yerine dosya imzası denetlenir.
        private static async Task<(byte[] Bytes, string ContentType)?> ReadProfilePhotoAsync(IFormFile photo, CancellationToken cancellationToken)
        {
            if (photo.Length is < 12 or > MaxPhotoBytes) return null;
            using var buffer = new MemoryStream((int)photo.Length);
            await photo.CopyToAsync(buffer, cancellationToken);
            var bytes = buffer.ToArray();
            if (bytes.Length is < 12 or > MaxPhotoBytes) return null;

            if (bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
                return (bytes, "image/png");
            if (bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 }))
                return (bytes, "image/jpeg");
            if (bytes.AsSpan().StartsWith("RIFF"u8) && bytes.AsSpan(8).StartsWith("WEBP"u8))
                return (bytes, "image/webp");
            return null;
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ProfilePhoto()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user?.ProfilePhoto is not { Length: > 0 } bytes || user.ProfilePhotoType is not { } type)
                return NotFound();

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(bytes, type);
        }

        [HttpGet]
        public IActionResult ChangePassword() => View();

        // Identity mevcut şifreyi ve yeni şifre politikasını denetler, sonra oturum çerezini yenileriz.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, [FromServices] SignInManager<AppUser> signInManager)
        {
            if (!ModelState.IsValid) return View(model);
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return Forbid();

            var changed = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.Password);
            if (!changed.Succeeded)
            {
                AddIdentityErrors(changed);
                return View(model);
            }

            await signInManager.RefreshSignInAsync(user);
            TempData["MailboxStatus"] = "Şifren değiştirildi.";
            return RedirectToAction(nameof(Profile));
        }

        private void AddIdentityErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, IdentityMessages.Describe(error));
        }
    }
}
