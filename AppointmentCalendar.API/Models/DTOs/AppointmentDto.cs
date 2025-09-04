namespace AppointmentCalendar.API.Models.DTOs
{
    using System;

    public class AppointmentDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int UserId { get; set; } 
        public string? GoogleEventId { get; set; }
        public string? GoogleCalendarId { get; set; }
    }
}
