using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PrivyNet_Backend.Data;
using PrivyNet_Backend.Models;
using PrivyNet_Backend.Services;
using System.Security.Claims;
using System.Threading.Tasks;

namespace PrivyNet_Backend.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly AppDbContext _context;

        public ChatHub(AppDbContext context)
        {
            _context = context;
        }

        public async Task SendMessage(int receiverId, string message)
        {
            var senderId = int.Parse(Context.User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var isAllowed = await _context.Follows
                .AnyAsync(f => f.FollowerId == senderId && f.FolloweeId == receiverId && f.IsAccepted);

            if (!isAllowed)
                throw new HubException("Not authorized to send message.");

            var encryptedMessage = EncryptionService.Encrypt(message);
            var messageEntity = new Message
            {
                SenderId = senderId,
                ReceiverId = receiverId,
                EncryptedContent = encryptedMessage
            };

            _context.Messages.Add(messageEntity);
            await _context.SaveChangesAsync();

            await Clients.User(receiverId.ToString()).SendAsync("ReceiveMessage", senderId, encryptedMessage);
        }
    }
}