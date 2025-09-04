using AppointmentCalendar.API.Models.DTOs;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;

namespace AppointmentCalendar.API.Services
{
    public class GoogleCalendarService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public GoogleCalendarService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private CalendarService GetCalendarService(string accessToken)
        {
            var credential = GoogleCredential.FromAccessToken(accessToken);
            return new CalendarService(new BaseClientService.Initializer()
            {
                HttpClientInitializer = credential,
                ApplicationName = "AppointmentCalendarApp"
            });
        }

        public async Task<Event> CreateEventAsync(string accessToken, AppointmentDto appointment)
        {
            var service = GetCalendarService(accessToken);

            var newEvent = new Event
            {
                Summary = appointment.Title,
                Description = appointment.Description,
                Start = new EventDateTime
                {
                    DateTime = appointment.StartDate,
                    TimeZone = "Europe/Istanbul"
                },
                End = new EventDateTime
                {
                    DateTime = appointment.EndDate,
                    TimeZone = "Europe/Istanbul"
                }
            };

            var request = service.Events.Insert(newEvent, "primary");
            return await request.ExecuteAsync();
        }

        public async Task<Event> UpdateEventAsync(string accessToken, AppointmentDto appointment)
        {
            var service = GetCalendarService(accessToken);

            var existingEvent = await service.Events.Get("primary", appointment.GoogleEventId).ExecuteAsync();
            existingEvent.Summary = appointment.Title;
            existingEvent.Description = appointment.Description;
            existingEvent.Start = new EventDateTime { DateTime = appointment.StartDate, TimeZone = "Europe/Istanbul" };
            existingEvent.End = new EventDateTime { DateTime = appointment.EndDate, TimeZone = "Europe/Istanbul" };

            var updateRequest = service.Events.Update(existingEvent, "primary", existingEvent.Id);
            return await updateRequest.ExecuteAsync();
        }

        public async Task DeleteEventAsync(string accessToken, string googleEventId)
        {
            var service = GetCalendarService(accessToken);
            var deleteRequest = service.Events.Delete("primary", googleEventId);
            await deleteRequest.ExecuteAsync();
        }
    }
}
