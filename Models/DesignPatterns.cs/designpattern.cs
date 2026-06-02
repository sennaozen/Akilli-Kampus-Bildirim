using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Mail;

namespace AkilliKampusWeb.Models
{
    // ==========================================
    // 1. DOMAIN LAYER
    // ==========================================
    public enum AnnouncementType { Exam, Event, FoodMenu, Library }
    public enum NotificationType { Email, SMS, Push }
    public enum UserRole { Admin, Student, Teacher }

    public abstract class Announcement
    {
        // Sarı uyarıları gizlemek için varsayılan boş değerler atandı
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime PublishDate { get; set; } = DateTime.Now;
        public string TypeName { get; set; } = string.Empty;
        public abstract string GetDetails();
    }

    public class ExamAnnouncement : Announcement { public override string GetDetails() => $"[SINAV] {Title}: {Content}"; }
    public class EventAnnouncement : Announcement { public override string GetDetails() => $"[ETKİNLİK] {Title}: {Content}"; }
    public class FoodMenuAnnouncement : Announcement { public override string GetDetails() => $"[YEMEK] {Title}: {Content}"; }
    public class LibraryAnnouncement : Announcement { public override string GetDetails() => $"[KÜTÜPHANE] {Title}: {Content}"; }

    public interface INotification
    {
        void Send(string userEmail, string userName, string message);
        string ChannelName { get; }
    }

    // ==========================================
    // 2. INFRASTRUCTURE LAYER (SINGLETON & EMAIL)
    // ==========================================
    public class Logger
    {
        private static Logger? _instance;
        private static readonly object _lock = new object();
        public List<string> Logs { get; set; } = new List<string>();

        private Logger() { }
        public static Logger Instance
        {
            get { lock (_lock) { if (_instance == null) _instance = new Logger(); return _instance; } }
        }
        public void Log(string message) => Logs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    public class EmailNotification : INotification
    {
        public string ChannelName => "EMAIL";

        public void Send(string userEmail, string userName, string message)
        {
            try
            {
                // DİKKAT: BURAYA KENDİ 16 HANELİ ŞİFRENİ YAZMALISIN
                string fromEmail = "senawhoz@gmail.com";
                string appPassword = "kbxw lhpx iyok zdhw"; // <--- BURAYI GÜNCELLE

                var smtpClient = new SmtpClient("smtp.gmail.com")
                {
                    Port = 587,
                    Credentials = new NetworkCredential(fromEmail, appPassword),
                    EnableSsl = true,
                };

                smtpClient.Send(fromEmail, userEmail, "Akıllı Kampüs Yeni Bildirim!", $"Merhaba {userName},\n\n{message}");
                Logger.Instance.Log($"📧 GERÇEK MAİL GÖNDERİLDİ -> {userEmail}");
            }
            catch (Exception ex)
            {
                Logger.Instance.Log($"❌ Mail Hatası ({userEmail}): {ex.Message}");
            }
        }
    }

    public class SMSNotification : INotification { public string ChannelName => "SMS"; public void Send(string e, string u, string m) { Logger.Instance.Log($"📱 SMS simüle edildi -> {e}"); } }
    public class PushNotification : INotification { public string ChannelName => "PUSH"; public void Send(string e, string u, string m) { Logger.Instance.Log($"🔔 PUSH simüle edildi -> {e}"); } }

    // ==========================================
    // 3. APPLICATION LAYER (FACTORY & OBSERVER)
    // ==========================================
    public class AnnouncementFactory
    {
        public static Announcement CreateAnnouncement(AnnouncementType type, string title, string content)
        {
            Announcement ann = type switch
            {
                AnnouncementType.Exam => new ExamAnnouncement { TypeName = "EXAM" },
                AnnouncementType.Event => new EventAnnouncement { TypeName = "EVENT" },
                AnnouncementType.FoodMenu => new FoodMenuAnnouncement { TypeName = "FOOD" },
                AnnouncementType.Library => new LibraryAnnouncement { TypeName = "LIBRARY" },
                _ => throw new Exception("Geçersiz tür")
            };
            ann.Title = title; ann.Content = content;
            return ann;
        }
    }

    public class NotificationFactory
    {
        public static INotification CreateNotification(NotificationType type)
        {
            return type switch
            {
                NotificationType.Email => new EmailNotification(),
                NotificationType.SMS => new SMSNotification(),
                NotificationType.Push => new PushNotification(),
                _ => throw new Exception("Geçersiz bildirim")
            };
        }
    }

    public interface IObserver
    {
        string Name { get; }
        string Email { get; }
        string Password { get; } // Şifre arayüzü eklendi
        UserRole Role { get; }
        NotificationType Preference { get; }
        void Update(Announcement announcement);
    }

    public class CampusUser : IObserver
    {
        public string Name { get; private set; }
        public string Email { get; private set; }
        public string Password { get; private set; } // ŞİFRE ALANI BURADA!
        public UserRole Role { get; private set; }
        public NotificationType Preference { get; private set; }

        // 5 Bağımsız değişken alan Constructor (Oluşturucu)
        public CampusUser(string name, string email, string password, UserRole role, NotificationType pref)
        {
            Name = name; 
            Email = email; 
            Password = password; 
            Role = role; 
            Preference = pref;
        }

        public void Update(Announcement announcement)
        {
            var notification = NotificationFactory.CreateNotification(Preference);
            notification.Send(Email, Name, announcement.GetDetails());
        }
    }

    public class AnnouncementPublisher
    {
        private List<IObserver> _users = new List<IObserver>();
        public List<Announcement> History = new List<Announcement>();

        public void Attach(IObserver user) => _users.Add(user);

        public void Publish(Announcement announcement)
        {
            History.Insert(0, announcement);
            Logger.Instance.Log($"📢 DUYURU YAYINLANDI: {announcement.Title}");
            foreach (var user in _users)
            {
                user.Update(announcement);
            }
        }
    }

    public static class DatabaseMock
    {
        public static List<IObserver> Users = new List<IObserver>();
        public static AnnouncementPublisher Publisher = new AnnouncementPublisher();
        public static IObserver? CurrentLoggedInUser { get; set; } 

        static DatabaseMock()
        {
            // SENA ÖZEN - SABİT ADMİN KULLANICISI
            // Şifren: sena123
            var admin = new CampusUser("Sena Özen", "senawhoz@gmail.com", "sena123", UserRole.Admin, NotificationType.Email);
            Users.Add(admin);
            Publisher.Attach(admin);
        }
    }
}