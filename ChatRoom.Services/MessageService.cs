using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;

namespace ChatRoom.Services
{
    public class MessageService : IMessageService
    {
        private readonly ApplicationDbContext dbContext;

        public MessageService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<int> SaveMessageAsync(int chatRoomId, string ownerId, string content)
        {
            Message message = new Message
            {
                Content = content,
                ChatRoomId = chatRoomId,
                OwnerId = ownerId,
            };

            await this.dbContext.Messages.AddAsync(message);
            await this.dbContext.SaveChangesAsync();

            return message.Id;
        }
    }
}
