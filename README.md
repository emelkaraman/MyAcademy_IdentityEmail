# Postane · Identity Email

Postane, MY Akademi .NET Bootcamp kapsamında geliştirdiğim bir kurum içi mesajlaşma uygulaması. Kullanıcılar doğrulanmış hesaplarıyla birbirlerine uygulama içinde mesaj gönderebiliyor. Gerçek e-posta, kayıt doğrulaması ve şifre sıfırlama için kullanılıyor.

## Uygulamada neler var?

- **Hesap** · Altı haneli e-posta doğrulama kodu, kodu yeniden isteme, beni hatırla ve başarısız girişlerde geçici hesap kilidi.
- **Mesajlaşma** · Gelen ve gönderilen kutuları, mesaj arama, alıcı kontrolü, mesaj detayı, yanıt, iletme ve okunma durumu.
- **Kişisel posta kutusu** · Taslaklar, yıldızlı mesajlar, etiketler ve çöp kutusundan geri yükleme. Bir mesajı kendi kutundan silmen diğer kişinin kopyasını etkilemiyor.
- **Profil** · Ad ve soyad düzenleme, profil fotoğrafı yükleme, şifre değiştirme ve e-posta bağlantısıyla şifre sıfırlama.
- **Dashboard** · Kullanıcıya özel altı sayaç, son yedi günün mesaj trafiği ve gelen kutusunun okunma dağılımı.

## Kullanılan teknolojiler

.NET 10, ASP.NET Core MVC ve Identity, Entity Framework Core, SQL Server, MailKit, MimeKit, Razor, Bootstrap 5, JavaScript ve Chart.js.

## Yerel kurulum

.NET 10 SDK, bir SQL Server örneği ve e-posta akışlarını denemek için SMTP hesabı gerekiyor. Aşağıdaki komutları depo kökünden PowerShell ile çalıştırabilirsin.

```powershell
$project = "MyAcademy_IdentityEmail/MyAcademy_IdentityEmail.csproj"

dotnet restore $project
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=Postane;Trusted_Connection=True;TrustServerCertificate=True" --project $project

dotnet user-secrets set "Smtp:Host" "smtp.example.com" --project $project
dotnet user-secrets set "Smtp:Port" "587" --project $project
dotnet user-secrets set "Smtp:Email" "sender@example.com" --project $project
dotnet user-secrets set "Smtp:Password" "<SMTP parolan>" --project $project
```

Bağlantı dizesini ve SMTP örneklerini kendi geliştirme ortamına göre değiştir. SMTP sağlayıcın uygulama parolası istiyorsa, e-posta hesabının normal parolası yerine onu kullan. User Secrets yerel geliştirme içindir ve bu değerler Git’e eklenmez.

EF CLI bilgisayarında yoksa önce `dotnet tool install --global dotnet-ef --version 10.0.15` komutunu çalıştır. Sonra migration’ları uygula ve projeyi başlat.

```powershell
dotnet ef database update --project $project
dotnet run --project $project --launch-profile https
```

Visual Studio kullanıyorsan migration’lar için Package Manager Console’daki `Update-Database` komutunu da kullanabilirsin. Uygulama açıldığında iki hesap oluşturup doğrulayarak mesaj gönderme, yanıt ve çöp kutusu akışlarını deneyebilirsin.

### Şifre sıfırlama bağlantıları

Yerel geliştirmede sıfırlama bağlantısı uygulamanın çalıştığı adresi kullanır. E-postadaki `localhost` bağlantısını uygulamanın açık olduğu bilgisayarda aç. Yayında `Smtp:PublicBaseUrl` ayarına uygulamanın dışarıdan erişilebilir HTTPS adresini ver. Bağlantı dizesi ve SMTP kimlik bilgileri için yayın ortamının gizli ayarlarını kullan.

## Kodda nereden başlamalı?

| Dosya | Sorumluluk |
| --- | --- |
| [MessageController](MyAcademy_IdentityEmail/Controllers/MessageController.cs) | Mesaj kutuları, arama, detay, yanıt ve gönderim |
| [MessageController.Mailbox](MyAcademy_IdentityEmail/Controllers/MessageController.Mailbox.cs) | Taslaklar, kişisel mesaj işlemleri ve dashboard istatistikleri |
| [MessageController.Profile](MyAcademy_IdentityEmail/Controllers/MessageController.Profile.cs) | Profil düzenleme, fotoğraf ve şifre değiştirme |
| [PasswordController](MyAcademy_IdentityEmail/Controllers/PasswordController.cs) ve [SmtpMailService](MyAcademy_IdentityEmail/Services/SmtpMailService.cs) | Sıfırlama bağlantıları ve e-posta gönderimi |
| [Migrations](MyAcademy_IdentityEmail/Migrations) | SQL Server şeması ve sürüm geçişleri |
