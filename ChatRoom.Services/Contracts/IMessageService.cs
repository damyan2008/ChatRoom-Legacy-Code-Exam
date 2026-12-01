using System.Threading.Tasks;

namespace ChatRoom.Services.Contracts
{
    public interface IMessageService
    {
        /// <summary>Saves a new message in the room and returns its id.</summary>
        Task<int> SaveMessageAsync(int chatRoomId, string ownerId, string content);
    }
}
