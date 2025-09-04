namespace AppointmentCalendar.API.Models.DTOs
{
    using System.ComponentModel.DataAnnotations;

    public class ConnectGoogleDto
    {
        [Required]
        public string AnonymousUserId { get; set; } = string.Empty; 
    }
}
