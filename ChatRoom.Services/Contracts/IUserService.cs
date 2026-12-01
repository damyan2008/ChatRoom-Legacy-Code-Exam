using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IUserService
    {
        /// <summary>Returns the users who are not members of the room, or null if the room does not exist.</summary>
        Task<UserFormModel> GetUsersToAddAsync(int chatRoomId);

        /// <summary>Returns the room's members other than its owner, or null if the room does not exist.</summary>
        Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId);

        /// <summary>Adds a user to the room, provided the acting user owns it.</summary>
        Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId);

        /// <summary>Removes a user from the room, provided the acting user owns it.</summary>
        Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId);
    }
}
