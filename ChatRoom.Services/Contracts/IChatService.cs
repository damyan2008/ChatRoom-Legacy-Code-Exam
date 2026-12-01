using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        Task<bool> ExistsAsync(int chatRoomId);

        Task<bool> IsMemberAsync(int chatRoomId, string userId);

        Task<bool> IsOwnerAsync(int chatRoomId, string userId);

        /// <summary>Returns the room's messages and members, or null if the room does not exist.</summary>
        Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId);

        /// <summary>Returns the room's id, name and owner id, or null if the room does not exist.</summary>
        Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId);

        /// <summary>Creates a room owned by the given user, adds the owner as a member and returns the new room id.</summary>
        Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId);

        /// <summary>Deletes the room with its messages and memberships. Returns false if the room does not exist.</summary>
        Task<bool> DeleteChatRoomAsync(int chatRoomId);

        /// <summary>Renames the room. Returns false if the room does not exist.</summary>
        Task<bool> EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model);
    }
}
