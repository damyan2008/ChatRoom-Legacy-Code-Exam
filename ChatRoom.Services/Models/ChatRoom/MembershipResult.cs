namespace ChatRoom.Services.Models.ChatRoom
{
    /// <summary>
    /// Outcome of an attempt to add or remove a chat room member.
    /// </summary>
    public enum MembershipResult
    {
        Success,
        RoomNotFound,
        UserNotFound,
        NotOwner,
        AlreadyMember,
        NotMember,
        CannotRemoveOwner,
    }
}
