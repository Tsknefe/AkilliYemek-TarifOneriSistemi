using System.Security.Claims;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AkilliYemekTarifOneriSistemi.Controllers
{
    [Authorize]
    public class SupportController : Controller
    {
        private readonly ISupportChatService _chat;

        public SupportController(ISupportChatService chat) => _chat = chat;

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index() => View(await _chat.GetMessagesAsync(UserId, readByAdmin: false));

        [HttpPost]
        public async Task<IActionResult> Send(string message)
        {
            await _chat.SendAsync(UserId, User.Identity?.Name, "User", message ?? "");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Poll(DateTimeOffset? afterUtc) =>
            Json((await _chat.GetMessagesAsync(UserId, false, afterUtc?.UtcDateTime))
                .Select(m => new { m.SenderRole, m.Message, createdAtUtc = m.CreatedAt.ToString("o") }));
    }
}
