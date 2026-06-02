using Microsoft.AspNetCore.Mvc;
using AkilliKampusWeb.Models;
using System.Linq;

namespace AkilliKampusWeb.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult PerformLogin(string email, string password)
        {
            // 1. SADECE E-POSTA İLE KULLANICIYI VERİTABANINDA ARA
            var existingUser = DatabaseMock.Users.FirstOrDefault(u => u.Email == email) as CampusUser;

            if (existingUser != null)
            {
                // 2. KULLANICI BULUNDU, ŞİFRESİ DOĞRU MU?
                if (existingUser.Password != password)
                {
                    TempData["ErrorMessage"] = "Hatalı şifre girdiniz! Lütfen tekrar deneyin.";
                    return RedirectToAction("Login");
                }
                
                // ŞİFRE DOĞRUYSA OTURUM AÇ
                DatabaseMock.CurrentLoggedInUser = existingUser;
                return RedirectToAction("Dashboard");
            }
            else
            {
                // KULLANICI YOKSA HATA VER (Artık giriş ekranından yeni kayıt olunamaz)
                TempData["ErrorMessage"] = "Sistemde böyle bir hesap bulunamadı! Lütfen Yöneticinize (Sena Özen) başvurun.";
                return RedirectToAction("Login");
            }
        }

        public IActionResult Dashboard()
        {
            if (DatabaseMock.CurrentLoggedInUser == null)
                return RedirectToAction("Login"); 

            ViewBag.CurrentUser = DatabaseMock.CurrentLoggedInUser;
            ViewBag.Users = DatabaseMock.Users;
            ViewBag.Announcements = DatabaseMock.Publisher.History;
            ViewBag.Logs = Logger.Instance.Logs;
            
            return View();
        }

        [HttpPost]
        public IActionResult PublishAnnouncement(string title, string content, AnnouncementType type)
        {
            var announcement = AnnouncementFactory.CreateAnnouncement(type, title, content);
            DatabaseMock.Publisher.Publish(announcement);
            return RedirectToAction("Dashboard");
        }

        [HttpPost]
        public IActionResult AddUser(string name, string email, string password, UserRole role, NotificationType pref)
        {
            // ADMİN TARAFINDAN YENİ KULLANICI EKLENDİĞİNDE:
            if (!DatabaseMock.Users.Exists(u => u.Email == email))
            {
                var newUser = new CampusUser(name, email, password, role, pref);
                DatabaseMock.Users.Add(newUser);
                DatabaseMock.Publisher.Attach(newUser);
                Logger.Instance.Log($"👤 Admin Yeni Kullanıcı Ekledi: {name}");

                // YENİ KULLANICIYA ŞİFRESİNİ GERÇEK MAİL OLARAK GÖNDERİYORUZ
                var notification = NotificationFactory.CreateNotification(NotificationType.Email);
                string messageBody = $"Akıllı Kampüs sistemine başarıyla kaydedildiniz.\n\nGiriş Bilgileriniz:\nE-Posta: {email}\nŞifre: {password}\n\nLütfen giriş yaparak kampüs duyurularını takip edin.";
                
                notification.Send(email, name, messageBody);
            }
            return RedirectToAction("Dashboard");
        }
        
        public IActionResult Logout()
        {
            DatabaseMock.CurrentLoggedInUser = null;
            return RedirectToAction("Login");
        }
    }
}