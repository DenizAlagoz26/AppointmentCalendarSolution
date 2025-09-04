using Microsoft.AspNetCore.Mvc;
using AppointmentCalendar.API.Models;
using AppointmentCalendar.API.Models.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Text.Json;
using AppointmentCalendar.API.Data;

namespace AppointmentCalendar.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GoogleAuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _dbContext;
        private readonly IHttpClientFactory _httpClientFactory;

        public GoogleAuthController(IConfiguration configuration, ApplicationDbContext dbContext, IHttpClientFactory httpClientFactory)
        {
            _configuration = configuration;
            _dbContext = dbContext;
            _httpClientFactory = httpClientFactory;
        }

        [HttpPost("token")]
        public async Task<IActionResult> ExchangeCodeForToken([FromBody] GoogleAuthCallbackDto dto)
        {
            if (string.IsNullOrEmpty(dto.Code) || string.IsNullOrEmpty(dto.State))
                return BadRequest("Eksik parametre: code veya state yok");

            var clientId = _configuration["GoogleCalendar:ClientId"];
            var clientSecret = _configuration["GoogleCalendar:ClientSecret"];
            var redirectUri = _configuration["GoogleCalendar:RedirectUri"]; 

            try
            {
                var client = _httpClientFactory.CreateClient();

                var tokenRequest = new HttpRequestMessage(HttpMethod.Post, "https://oauth2.googleapis.com/token")
                {
                    Content = new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        {"code", dto.Code},
                        {"client_id", clientId},
                        {"client_secret", clientSecret},
                        {"redirect_uri", redirectUri},
                        {"grant_type", "authorization_code"}
                    })
                };

                var tokenResponse = await client.SendAsync(tokenRequest);
                var tokenJson = await tokenResponse.Content.ReadAsStringAsync();

                if (!tokenResponse.IsSuccessStatusCode)
                {
                    return BadRequest(new { message = "Token alınamadı.", details = tokenJson });
                }

                var googleToken = JsonSerializer.Deserialize<GoogleTokenResponse>(tokenJson);

                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", googleToken!.access_token);
                var userInfoResp = await client.GetAsync("https://www.googleapis.com/oauth2/v2/userinfo");
                var userInfoJson = await userInfoResp.Content.ReadAsStringAsync();
                var googleUser = JsonSerializer.Deserialize<GoogleUserInfo>(userInfoJson);

                var userId = int.Parse(dto.State); 
                var user = await _dbContext.Users.Include(u => u.ExternalCalendarIntegrations)
                                                 .FirstOrDefaultAsync(u => u.Id == userId);
                if (user == null)
                    return NotFound("Kullanıcı bulunamadı.");

                var integration = new ExternalCalendarIntegration
                {
                    UserId = user.Id,
                    Provider = "Google",
                    AccessToken = googleToken.access_token,
                    RefreshToken = googleToken.refresh_token ?? "",
                    ExpiresAt = DateTime.UtcNow.AddSeconds(googleToken.expires_in),
                    Scopes = googleToken.scope,
                    ExternalUserId = googleUser!.id,
                    GoogleEmail = googleUser.email
                };

                _dbContext.ExternalCalendarIntegrations.Add(integration);
                await _dbContext.SaveChangesAsync();

                var result = new
                {
                    message = "Google hesabı başarıyla bağlandı",
                    integration = new
                    {
                        integration.Id,
                        integration.Provider,
                        integration.AccessToken,
                        integration.RefreshToken,
                        integration.ExpiresAt,
                        integration.Scopes,
                        integration.ExternalUserId,
                        integration.GoogleEmail,
                        integration.UserId
                    }
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Beklenmeyen bir hata oluştu.", details = ex.Message });
            }
        }
    }
}
