using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppointmentCalendar.API.Data;
using AppointmentCalendar.API.Models;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;

namespace AppointmentCalendar.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CalendarSyncController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CalendarSyncController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost("sync-from-google")]
        public async Task<IActionResult> SyncFromGoogleCalendar()
        {
            try
            {
                var integration = await _context.ExternalCalendarIntegrations
                    .FirstOrDefaultAsync(e => e.Provider == "Google");

                if (integration == null)
                {
                    return BadRequest("Google Calendar entegrasyonu bulunamadı. Önce Google hesabınızı bağlayın.");
                }

                if (DateTime.UtcNow > integration.ExpiresAt)
                {
                    return BadRequest("Google Calendar erişim süresi dolmuş. Lütfen tekrar bağlanın.");
                }

                var credential = Google.Apis.Auth.OAuth2.GoogleCredential.FromAccessToken(integration.AccessToken);
                var calendarService = new CalendarService(new BaseClientService.Initializer
                {
                    HttpClientInitializer = credential
                });

                var timeMin = DateTime.UtcNow.AddDays(-30);
                var timeMax = DateTime.UtcNow.AddDays(30);

                var eventsRequest = calendarService.Events.List("primary");
                eventsRequest.TimeMin = timeMin;
                eventsRequest.TimeMax = timeMax;
                eventsRequest.SingleEvents = true;
                eventsRequest.OrderBy = EventsResource.ListRequest.OrderByEnum.StartTime;

                var events = await eventsRequest.ExecuteAsync();

                var syncResults = new List<object>();
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == integration.UserId);

                if (user == null)
                {
                    return BadRequest("Kullanıcı bulunamadı.");
                }

                foreach (var googleEvent in events.Items)
                {
                    if (googleEvent.Start?.DateTime == null || googleEvent.End?.DateTime == null)
                        continue;

                    var existingAppointment = await _context.Appointments
                        .FirstOrDefaultAsync(a => a.GoogleEventId == googleEvent.Id);

                    if (existingAppointment == null)
                    {
                        var appointment = new Appointment
                        {
                            Title = googleEvent.Summary ?? "Başlıksız Etkinlik",
                            Description = googleEvent.Description ?? "",
                            StartDate = googleEvent.Start.DateTime.Value,
                            EndDate = googleEvent.End.DateTime.Value,
                            UserId = user.Id,
                            GoogleEventId = googleEvent.Id,
                            GoogleCalendarId = "primary"
                        };

                        _context.Appointments.Add(appointment);
                        syncResults.Add(new { 
                            action = "created", 
                            title = appointment.Title, 
                            startDate = appointment.StartDate 
                        });
                    }
                    else
                    {
                        var hasChanges = false;

                        if (existingAppointment.Title != googleEvent.Summary)
                        {
                            existingAppointment.Title = googleEvent.Summary ?? existingAppointment.Title;
                            hasChanges = true;
                        }

                        if (existingAppointment.Description != googleEvent.Description)
                        {
                            existingAppointment.Description = googleEvent.Description ?? existingAppointment.Description;
                            hasChanges = true;
                        }

                        if (existingAppointment.StartDate != googleEvent.Start.DateTime.Value)
                        {
                            existingAppointment.StartDate = googleEvent.Start.DateTime.Value;
                            hasChanges = true;
                        }

                        if (existingAppointment.EndDate != googleEvent.End.DateTime.Value)
                        {
                            existingAppointment.EndDate = googleEvent.End.DateTime.Value;
                            hasChanges = true;
                        }

                        if (hasChanges)
                        {
                            syncResults.Add(new { 
                                action = "updated", 
                                title = existingAppointment.Title, 
                                startDate = existingAppointment.StartDate 
                            });
                        }
                    }
                }

                await _context.SaveChangesAsync();

                return Ok(new { 
                    message = "Google Calendar senkronizasyonu tamamlandı",
                    syncedEvents = syncResults.Count,
                    details = syncResults
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Google Calendar senkronizasyonu başarısız", details = ex.Message });
            }
        }

        [HttpGet("status")]
        public async Task<IActionResult> GetSyncStatus()
        {
            try
            {
                var integration = await _context.ExternalCalendarIntegrations
                    .FirstOrDefaultAsync(e => e.Provider == "Google");

                if (integration == null)
                {
                    return Ok(new { 
                        isConnected = false, 
                        message = "Google Calendar bağlı değil" 
                    });
                }

                var isTokenValid = DateTime.UtcNow < integration.ExpiresAt;
                var lastSync = await _context.Appointments
                    .Where(a => !string.IsNullOrEmpty(a.GoogleEventId))
                    .OrderByDescending(a => a.StartDate)
                    .FirstOrDefaultAsync();

                return Ok(new
                {
                    isConnected = true,
                    provider = integration.Provider,
                    email = integration.GoogleEmail,
                    isTokenValid = isTokenValid,
                    expiresAt = integration.ExpiresAt,
                    lastSync = lastSync?.StartDate,
                    totalSyncedEvents = await _context.Appointments
                        .CountAsync(a => !string.IsNullOrEmpty(a.GoogleEventId))
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Durum kontrolü başarısız", details = ex.Message });
            }
        }

        [HttpDelete("disconnect")]
        public async Task<IActionResult> DisconnectGoogleCalendar()
        {
            try
            {
                var integration = await _context.ExternalCalendarIntegrations
                    .FirstOrDefaultAsync(e => e.Provider == "Google");

                if (integration == null)
                {
                    return NotFound("Google Calendar entegrasyonu bulunamadı.");
                }

                var appointments = await _context.Appointments
                    .Where(a => a.UserId == integration.UserId)
                    .ToListAsync();

                foreach (var appointment in appointments)
                {
                    appointment.GoogleEventId = null;
                    appointment.GoogleCalendarId = null;
                }

                _context.ExternalCalendarIntegrations.Remove(integration);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Google Calendar entegrasyonu kaldırıldı. Randevular korundu." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Entegrasyon kaldırılamadı", details = ex.Message });
            }
        }

        [HttpPost("sync-range")]
        public async Task<IActionResult> SyncDateRange([FromBody] DateRangeRequest request)
        {
            try
            {
                var integration = await _context.ExternalCalendarIntegrations
                    .FirstOrDefaultAsync(e => e.Provider == "Google");

                if (integration == null)
                {
                    return BadRequest("Google Calendar entegrasyonu bulunamadı.");
                }

                var credential = Google.Apis.Auth.OAuth2.GoogleCredential.FromAccessToken(integration.AccessToken);
                var calendarService = new CalendarService(new BaseClientService.Initializer
                {
                    HttpClientInitializer = credential
                });

                var eventsRequest = calendarService.Events.List("primary");
                eventsRequest.TimeMin = request.StartDate;
                eventsRequest.TimeMax = request.EndDate;
                eventsRequest.SingleEvents = true;
                eventsRequest.OrderBy = EventsResource.ListRequest.OrderByEnum.StartTime;

                var events = await eventsRequest.ExecuteAsync();

                return Ok(new { 
                    message = "Tarih aralığı senkronizasyonu tamamlandı",
                    eventsCount = events.Items?.Count ?? 0,
                    events = events.Items?.Select(e => new {
                        id = e.Id,
                        title = e.Summary,
                        start = e.Start?.DateTime,
                        end = e.End?.DateTime,
                        description = e.Description
                    })
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = "Tarih aralığı senkronizasyonu başarısız", details = ex.Message });
            }
        }
    }

    public class DateRangeRequest
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }
} 