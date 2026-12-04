using Microsoft.AspNetCore.Mvc;
using MyAcademy_IdentityEmail.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyAcademy_IdentityEmail.Entities;
using MyAcademy_IdentityEmail.Models;

namespace MyAcademy_IdentityEmail.Controllers
{
    public class MessageController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public MessageController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Inbox()
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrWhiteSpace(user?.Email))
            {
                return Forbid();
            }
            var values = await _context.Messages
                .Where(m => m.ReceiverEmail == user.Email).OrderByDescending(m => m.SendDate)
                .ToListAsync();

            return View(values); 
        }
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Sendbox()
        {
            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrWhiteSpace(user?.Email))
            {
                return Forbid();
            }

            var messages = await _context.Messages
                .Where(m => m.SenderEmail == user.Email)
                .ToListAsync();

            return View(messages);
        }
        [Authorize]
        [HttpGet]
        public IActionResult CreateMessage()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMessage(CreateMessageViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (string.IsNullOrWhiteSpace(user?.Email))
            {
                return Forbid();
            }

            const int defaultCategoryId = 1;
            if (!await _context.Categories.AnyAsync(category => category.CategoryID == defaultCategoryId))
            {
                ModelState.AddModelError(string.Empty, "Varsayılan mesaj kategorisi bulunamadı.");
                return View(model);
            }

            _context.Messages.Add(new Message
            {
                ReceiverEmail = model.ReceiverEmail.Trim(),
                Subject = model.Subject.Trim(),
                MessageDetail = model.MessageDetail,
                SenderEmail = user.Email,
                SendDate = DateTime.Now,
                IsRead = false,
                CategoryID = defaultCategoryId
            });
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Sendbox));
        }
    }
}
