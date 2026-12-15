using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiMVC.Models
{
    public enum AppointmentStatus
    {
        [Display(Name = "Bekliyor")]
        Pending = 0,

        [Display(Name = "Onaylandı")]
        Approved = 1,

        [Display(Name = "Reddedildi")]
        Rejected = 2,

        [Display(Name = "Tamamlandı")]
        Completed = 3,

        [Display(Name = "İptal Edildi")]
        Cancelled = 4
    }

    public static class AppointmentStatusExtensions
    {
        public static string ToTurkishLabel(this AppointmentStatus status) => status switch
        {
            AppointmentStatus.Pending => "Bekliyor",
            AppointmentStatus.Approved => "Onaylandı",
            AppointmentStatus.Rejected => "Reddedildi",
            AppointmentStatus.Completed => "Tamamlandı",
            AppointmentStatus.Cancelled => "İptal Edildi",
            _ => status.ToString()
        };

        public static string ToTurkishDayName(this DayOfWeek day) => day switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            DayOfWeek.Sunday => "Pazar",
            _ => day.ToString()
        };
    }
}

