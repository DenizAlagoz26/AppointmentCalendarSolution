namespace AppointmentCalendar.API.Models.DTOs
{
    // Models/DTOs/UpdateAppointmentDto.cs
    using System;
    using System.ComponentModel.DataAnnotations;

    public class UpdateAppointmentDto
    {
        [Required]
        public string Title { get; set; }
        public string? Description { get; set; }
        [Required]
        public DateTime StartDate { get; set; }
        [Required]
        public DateTime EndDate { get; set; }
        public bool SyncToGoogle { get; set; } // Google'a senkronize edilsin mi?
    }
}
