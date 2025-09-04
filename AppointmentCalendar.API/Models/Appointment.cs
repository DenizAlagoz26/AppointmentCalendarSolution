namespace AppointmentCalendar.API.Models
{
    using System;

    public class Appointment
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public string? GoogleEventId { get; set; } 
        public string? GoogleCalendarId { get; set; } 
    }
}
