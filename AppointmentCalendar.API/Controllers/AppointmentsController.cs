using Microsoft.AspNetCore.Mvc;
using AppointmentCalendar.API.Models;
using AppointmentCalendar.API.Models.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text;
using AppointmentCalendar.API.Data;

namespace AppointmentCalendar.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AppointmentsController : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IHttpClientFactory _httpClientFactory;

        public AppointmentsController(ApplicationDbContext dbContext, IHttpClientFactory httpClientFactory)
        {
            _dbContext = dbContext;
            _httpClientFactory = httpClientFactory;
        }

        [HttpPost]
        public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentDto dto, [FromQuery] int userId)
        {
            var user = await _dbContext.Users.Include(u => u.ExternalCalendarIntegrations)
                                             .FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null) return NotFound("Kullanıcı bulunamadı.");

            var appointment = new Appointment
            {
                Title = dto.Title,
                Description = dto.Description ?? "",
                StartDate = dto.StartDate.ToUniversalTime(),
                EndDate = dto.EndDate.ToUniversalTime(),
                UserId = user.Id
            };

            _dbContext.Appointments.Add(appointment);
            await _dbContext.SaveChangesAsync();

            if (dto.SyncToGoogle)
            {
                var googleIntegration = user.ExternalCalendarIntegrations
                    .FirstOrDefault(i => i.Provider == "Google");

                if (googleIntegration != null)
                {
                    try
                    {
                        var client = _httpClientFactory.CreateClient();
                        client.DefaultRequestHeaders.Authorization =
                            new AuthenticationHeaderValue("Bearer", googleIntegration.AccessToken);

                        var eventPayload = new
                        {
                            summary = appointment.Title,
                            description = appointment.Description,
                            start = new { dateTime = appointment.StartDate.ToString("yyyy-MM-ddTHH:mm:ssZ") },
                            end = new { dateTime = appointment.EndDate.ToString("yyyy-MM-ddTHH:mm:ssZ") }
                        };

                        var content = new StringContent(JsonSerializer.Serialize(eventPayload), Encoding.UTF8, "application/json");
                        var response = await client.PostAsync("https://www.googleapis.com/calendar/v3/calendars/primary/events", content);

                        if (response.IsSuccessStatusCode)
                        {
                            var json = await response.Content.ReadAsStringAsync();
                            var createdEvent = JsonSerializer.Deserialize<GoogleEventResponse>(json);

                            appointment.GoogleEventId = createdEvent!.id;
                            appointment.GoogleCalendarId = "primary";
                            await _dbContext.SaveChangesAsync();
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Google Calendar sync hatası: {ex.Message}");
                    }
                }
            }

            var resultDto = new AppointmentDto
            {
                Id = appointment.Id,
                Title = appointment.Title,
                Description = appointment.Description,
                StartDate = appointment.StartDate,
                EndDate = appointment.EndDate,
                UserId = appointment.UserId,
                GoogleEventId = appointment.GoogleEventId,
                GoogleCalendarId = appointment.GoogleCalendarId
            };

            return CreatedAtAction(nameof(GetAppointments), new { userId = appointment.UserId }, resultDto);
        }

        [HttpGet]
        public async Task<IActionResult> GetAppointments([FromQuery] int userId)
        {
            var appointmentsDto = await _dbContext.Appointments
                .Where(a => a.UserId == userId)
                .Select(a => new AppointmentDto
                {
                    Id = a.Id,
                    Title = a.Title,
                    Description = a.Description,
                    StartDate = a.StartDate,
                    EndDate = a.EndDate,
                    UserId = a.UserId,
                    GoogleEventId = a.GoogleEventId,
                    GoogleCalendarId = a.GoogleCalendarId
                }).ToListAsync();

            return Ok(appointmentsDto);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAppointment(int id, [FromBody] UpdateAppointmentDto dto, [FromQuery] int userId)
        {
            var appointment = await _dbContext.Appointments.FindAsync(id);
            if (appointment == null) return NotFound();

            appointment.Title = dto.Title;
            appointment.Description = dto.Description ?? "";
            appointment.StartDate = dto.StartDate.ToUniversalTime();
            appointment.EndDate = dto.EndDate.ToUniversalTime();

            await _dbContext.SaveChangesAsync();

            if (dto.SyncToGoogle && !string.IsNullOrEmpty(appointment.GoogleEventId))
            {
                var googleIntegration = await _dbContext.ExternalCalendarIntegrations
                    .FirstOrDefaultAsync(i => i.Provider == "Google" && i.UserId == userId);

                if (googleIntegration != null)
                {
                    try
                    {
                        var client = _httpClientFactory.CreateClient();
                        client.DefaultRequestHeaders.Authorization =
                            new AuthenticationHeaderValue("Bearer", googleIntegration.AccessToken);

                        var eventPayload = new
                        {
                            summary = appointment.Title,
                            description = appointment.Description,
                            start = new { dateTime = appointment.StartDate.ToString("yyyy-MM-ddTHH:mm:ssZ") },
                            end = new { dateTime = appointment.EndDate.ToString("yyyy-MM-ddTHH:mm:ssZ") }
                        };

                        var content = new StringContent(JsonSerializer.Serialize(eventPayload), Encoding.UTF8, "application/json");
                        await client.PutAsync($"https://www.googleapis.com/calendar/v3/calendars/primary/events/{appointment.GoogleEventId}", content);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Google Calendar update hatası: {ex.Message}");
                    }
                }
            }

            return Ok(appointment);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAppointment(int id, [FromQuery] int userId)
        {
            var appointment = await _dbContext.Appointments.FindAsync(id);
            if (appointment == null) return NotFound("Randevu bulunamadı.");

            if (!string.IsNullOrEmpty(appointment.GoogleEventId))
            {
                var googleIntegration = await _dbContext.ExternalCalendarIntegrations
                    .FirstOrDefaultAsync(i => i.Provider == "Google" && i.UserId == userId);

                if (googleIntegration != null)
                {
                    try
                    {
                        var client = _httpClientFactory.CreateClient();
                        client.DefaultRequestHeaders.Authorization =
                            new AuthenticationHeaderValue("Bearer", googleIntegration.AccessToken);

                        await client.DeleteAsync($"https://www.googleapis.com/calendar/v3/calendars/primary/events/{appointment.GoogleEventId}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Google Calendar delete hatası: {ex.Message}");
                    }
                }
            }

            _dbContext.Appointments.Remove(appointment);
            await _dbContext.SaveChangesAsync();

            return Ok(new { message = "Randevu silindi." });
        }
    }

    public class GoogleEventResponse
    {
        public string id { get; set; } = string.Empty;
    }
}
