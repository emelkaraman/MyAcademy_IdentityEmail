using MailKit;
using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MimeKit;
using MyAcademy_IdentityEmail.Entities;
using MyAcademy_IdentityEmail.Models;
using MailKit.Security;

namespace MyAcademy_IdentityEmail.Controllers
{
    public class RegisterController : Controller
    {
        Random random = new Random();

        //ilk değer dahil ikinci değer dahil değil. 6 haneli doğrulama kodu üretmek için 100000 ile 1000000 arasında rastgele bir sayı üretiyoruz.
        int validationCode => random.Next(100000, 1000000);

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
            AppUser appUser=new AppUser()
            {
                Name = userRegisterViewModel.Name,
                Surname = userRegisterViewModel.Surname,
                Email = userRegisterViewModel.Email,
                UserName = userRegisterViewModel.UserName,
                ValidCode = validationCode
            };


            var result= await _userManager.CreateAsync(appUser, userRegisterViewModel.Password);
            if (result.Succeeded)
            {

                MimeMessage mineMessage = new MimeMessage();

                MailboxAddress mailboxAddressFrom = new MailboxAddress("Identity Postane", _configuration["Smtp:Email"]);
                mineMessage.From.Add(mailboxAddressFrom);

                MailboxAddress mailboxAddressTo = new MailboxAddress(userRegisterViewModel.Name + " " + userRegisterViewModel.Surname, userRegisterViewModel.Email);
                mineMessage.To.Add(mailboxAddressTo);

                mineMessage.Subject = "Doğrulama Kodu";
                var bodyBuilder = new BodyBuilder();

                bodyBuilder.TextBody = $"Doğrulama Kodunuz: {validationCode}";
                mineMessage.Body = bodyBuilder.ToMessageBody();


                SmtpClient smtpClient = new SmtpClient();
                smtpClient.Connect(_configuration["Smtp:Host"], int.Parse(_configuration["Smtp:Port"]), SecureSocketOptions.StartTls);
                smtpClient.Authenticate(_configuration["Smtp:Email"], _configuration["Smtp:Password"]);
                smtpClient.Send(mineMessage);
                smtpClient.Disconnect(true);

                return RedirectToAction("SignIn", "Login");
            }
            return View();
        }
    }
}
