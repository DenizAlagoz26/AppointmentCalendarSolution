namespace AppointmentCalendar.API.Models
{
    using System;

    public class ExternalCalendarIntegration
    {
        public int Id { get; set; }

        public int UserId { get; set; } 
        public User User { get; set; }

        public string Provider { get; set; } 

        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public DateTime ExpiresAt { get; set; } 
        public string Scopes { get; set; } 
        public string ExternalUserId { get; set; } 
        public string? GoogleEmail { get; set; } 
    }
}
