using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class SupportChatService : ISupportChatService
    {
        private readonly ApplicationDbContext _context;

        public SupportChatService(ApplicationDbContext context) => _context = context;

        public async Task<List<SupportMessage>> GetMessagesAsync(string userId, bool readByAdmin, DateTime? afterUtc = null)
        {
            var thread = await _context.SupportThreads.FirstOrDefaultAsync(t => t.UserId == userId);
            if (thread == null) return new List<SupportMessage>();

            if (readByAdmin && thread.UnreadByAdminCount > 0) thread.UnreadByAdminCount = 0;
            if (!readByAdmin && thread.UnreadByUserCount > 0) thread.UnreadByUserCount = 0;
            await _context.SaveChangesAsync();

            var query = _context.SupportMessages.AsNoTracking().Where(m => m.ThreadId == thread.Id);
            if (afterUtc.HasValue) query = query.Where(m => m.CreatedAt > afterUtc.Value);
            var messages = await query.OrderByDescending(m => m.CreatedAt).Take(200).ToListAsync();
            messages.Reverse();
            foreach (var m in messages) m.CreatedAt = DateTime.SpecifyKind(m.CreatedAt, DateTimeKind.Utc);
            return messages;
        }

        public async Task SendAsync(string userId, string? userEmail, string senderRole, string message)
        {
            message = message.Trim();
            if (message.Length == 0) return;
            if (message.Length > 2000) message = message[..2000];

            var thread = await _context.SupportThreads.FirstOrDefaultAsync(t => t.UserId == userId);
            if (thread == null)
            {
                if (senderRole == "Admin") return;
                thread = new SupportThread { UserId = userId, Subject = userEmail };
                _context.SupportThreads.Add(thread);
            }

            thread.LastMessageAt = DateTime.UtcNow;
            thread.IsClosed = false;
            if (senderRole == "Admin") thread.UnreadByUserCount++; else thread.UnreadByAdminCount++;
            thread.Messages.Add(new SupportMessage
            {
                UserId = userId,
                UserEmail = userEmail,
                SenderRole = senderRole,
                Message = message
            });
            await _context.SaveChangesAsync();
        }

        public Task<List<SupportThread>> GetThreadsAsync(int take = 100) =>
            _context.SupportThreads.AsNoTracking().OrderByDescending(t => t.LastMessageAt).Take(take).ToListAsync();
    }
}
