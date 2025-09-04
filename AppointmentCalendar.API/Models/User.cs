namespace AppointmentCalendar.API.Models
{
    using System.Collections.Generic;

    public class User
    {
        public int Id { get; set; } 
                                   

        public ICollection<Appointment> Appointments { get; set; }
        public ICollection<ExternalCalendarIntegration> ExternalCalendarIntegrations { get; set; }
    }
}
