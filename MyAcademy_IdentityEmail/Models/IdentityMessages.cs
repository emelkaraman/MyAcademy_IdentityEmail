using Microsoft.AspNetCore.Identity;

namespace MyAcademy_IdentityEmail.Models
{
    // Identity parola kurallarını kullanırken form hatalarını Türkçe gösterir.
    public static class IdentityMessages
    {
        public static string Describe(IdentityError error) => error.Code switch
        {
            "PasswordMismatch" => "Mevcut şifre hatalı.",
            "PasswordRequiresDigit" => "Şifre en az bir rakam içermeli.",
            "PasswordRequiresLower" => "Şifre en az bir küçük harf içermeli.",
            "PasswordRequiresUpper" => "Şifre en az bir büyük harf içermeli.",
            "PasswordRequiresNonAlphanumeric" => "Şifre en az bir özel karakter içermeli.",
            "PasswordTooShort" => "Şifre en az 6 karakter olmalı.",
            "PasswordRequiresUniqueChars" => "Şifrede daha fazla farklı karakter kullan.",
            "DuplicateUserName" => "Bu kullanıcı adı zaten kullanılıyor.",
            "InvalidUserName" => "Kullanıcı adı için harf, rakam veya izin verilen noktalama işaretlerini kullan.",
            "InvalidEmail" => "Geçerli bir e-posta adresi gir.",
            "InvalidToken" => "Sıfırlama bağlantısı geçersiz veya süresi dolmuş. Yeni bir bağlantı iste.",
            _ => "İşlem tamamlanamadı. Bilgilerini kontrol edip tekrar dene."
        };
    }
}
