using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AkilliYemekTarifOneriSistemi.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminSupportController : Controller
    {
        private readonly ISupportChatService _chat;
        private readonly UserManager<IdentityUser> _users;

        public AdminSupportController(ISupportChatService chat, UserManager<IdentityUser> users)
        {
            _chat = chat;
            _users = users;
        }

        public async Task<IActionResult> Index() => View(await _chat.GetThreadsAsync());

        public async Task<IActionResult> Thread(string userId)
        {
            ViewBag.UserId = userId;
            ViewBag.UserEmail = (await _users.FindByIdAsync(userId))?.Email ?? "Silinmiş kullanıcı";
            return View(await _chat.GetMessagesAsync(userId, readByAdmin: true));
        }

        [HttpPost]
        public async Task<IActionResult> Send(string userId, string message)
        {
            await _chat.SendAsync(userId, null, "Admin", message ?? "");
            return RedirectToAction(nameof(Thread), new { userId });
        }

        public async Task<IActionResult> Poll(string userId, DateTimeOffset? afterUtc) =>
            Json((await _chat.GetMessagesAsync(userId, true, afterUtc?.UtcDateTime))
                .Select(m => new { m.SenderRole, m.Message, createdAtUtc = m.CreatedAt.ToString("o") }));
    }
}
