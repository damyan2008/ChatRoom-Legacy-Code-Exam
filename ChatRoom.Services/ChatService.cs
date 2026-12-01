using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext dbContext;

        public ChatService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public Task<bool> ExistsAsync(int chatRoomId)
            => this.dbContext.ChatRooms.AnyAsync(c => c.Id == chatRoomId);

        public Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);

        public Task<bool> IsOwnerAsync(int chatRoomId, string userId)
            => this.dbContext.ChatRooms
                .AnyAsync(c => c.Id == chatRoomId && c.OwnerId == userId);

        public async Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId)
        {
            string currentUserName = await this.dbContext.Users
                .Where(u => u.Id == currentUserId)
                .Select(u => u.UserName)
                .FirstOrDefaultAsync();

            return await this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomViewModel
                {
                    Id = c.Id,
                    CurrentUser = currentUserName,
                    OwnerId = c.OwnerId,
                    Messages = c.Messages
                        .OrderBy(m => m.Id)
                        .Select(m => new MessageViewModel
                        {
                            Content = m.Content,
                            Owner = m.Owner.UserName,
                        })
                        .ToList(),
                    Members = c.Members
                        .Select(m => m.ChatUser.UserName)
                        .ToList(),
                })
                .FirstOrDefaultAsync();
        }

        public Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId)
            => this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Owner = c.OwnerId,
                })
                .FirstOrDefaultAsync();

        public async Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId)
        {
            Data.ChatRoom room = new Data.ChatRoom
            {
                Name = model.Name,
                OwnerId = ownerId,
            };

            room.Members.Add(new ChatRoomUser { ChatUserId = ownerId });

            await this.dbContext.ChatRooms.AddAsync(room);
            await this.dbContext.SaveChangesAsync();

            return room.Id;
        }

        public async Task<bool> DeleteChatRoomAsync(int chatRoomId)
        {
            // Load dependents explicitly so they are removed even on providers
            // that do not enforce cascade deletes in the database (e.g. InMemory).
            Data.ChatRoom room = await this.dbContext.ChatRooms
                .Include(c => c.Members)
                .Include(c => c.Messages)
                .FirstOrDefaultAsync(c => c.Id == chatRoomId);

            if (room == null)
            {
                return false;
            }

            this.dbContext.ChatRooms.Remove(room);
            await this.dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return false;
            }

            room.Name = model.Name;
            await this.dbContext.SaveChangesAsync();

            return true;
        }
    }
}
