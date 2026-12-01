using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        // ---- Candidate lists ----

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            // London has GuestUser (owner) and GuestUserTwo as members; only Maria is not.
            UserFormModel model = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(model, Is.Not.Null);
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.UserMaria.UserName));
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsNullForMissingRoom()
        {
            Assert.That(await this.userService.GetUsersToAddAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            // London members are GuestUser (owner, not removable) and GuestUserTwo.
            UserFormModel model = await this.userService.GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(model, Is.Not.Null);
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsNullForMissingRoom()
        {
            Assert.That(await this.userService.GetUsersToRemoveAsync(999), Is.Null);
        }

        // ---- Adding members ----

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(londonId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.MembersOf(londonId), Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.Id,
                this.testDb.GuestUserTwo.Id,
                this.testDb.UserMaria.Id,
            }));

            // The candidate lists reflect the change.
            UserFormModel toAdd = await this.userService.GetUsersToAddAsync(londonId);
            Assert.That(toAdd.Users, Is.Empty);
            UserFormModel toRemove = await this.userService.GetUsersToRemoveAsync(londonId);
            Assert.That(toRemove.Users.Select(u => u.Id), Does.Contain(this.testDb.UserMaria.Id));
        }

        [Test]
        public async Task Test_AddUserToRoom_DuplicateDoesNotAddTwice()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(londonId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That(await this.MembersOf(londonId), Has.Length.EqualTo(2));
        }

        [Test]
        public async Task Test_AddUserToRoom_SecondAddOfSameUserIsRejected()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult first = await this.userService
                .AddUserToRoomAsync(londonId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);
            MembershipResult second = await this.userService
                .AddUserToRoomAsync(londonId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(first, Is.EqualTo(MembershipResult.Success));
            Assert.That(second, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That((await this.MembersOf(londonId)).Count(id => id == this.testDb.UserMaria.Id), Is.EqualTo(1));
        }

        [Test]
        public async Task Test_AddUserToRoom_NonOwnerCannotAdd()
        {
            // GuestUserTwo is a member of London but not its owner.
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(londonId, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.MembersOf(londonId), Does.Not.Contain(this.testDb.UserMaria.Id));
        }

        [Test]
        public async Task Test_AddUserToRoom_InvalidRoom()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(999, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(await this.CountMemberships(), Is.EqualTo(membershipsBefore));
        }

        [Test]
        public async Task Test_AddUserToRoom_InvalidUser()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult unknown = await this.userService
                .AddUserToRoomAsync(londonId, "no-such-user", this.testDb.GuestUser.Id);
            MembershipResult missing = await this.userService
                .AddUserToRoomAsync(londonId, null, this.testDb.GuestUser.Id);

            Assert.That(unknown, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(missing, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.MembersOf(londonId), Has.Length.EqualTo(2));
        }

        // ---- Removing members ----

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(londonId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.MembersOf(londonId), Is.EqualTo(new[] { this.testDb.GuestUser.Id }));

            // GuestUserTwo's membership of the other room is untouched.
            Assert.That(await this.MembersOf(this.testDb.UniChatRoom.Id), Does.Contain(this.testDb.GuestUserTwo.Id));

            // The candidate lists reflect the change.
            UserFormModel toRemove = await this.userService.GetUsersToRemoveAsync(londonId);
            Assert.That(toRemove.Users, Is.Empty);
            UserFormModel toAdd = await this.userService.GetUsersToAddAsync(londonId);
            Assert.That(toAdd.Users.Select(u => u.Id), Does.Contain(this.testDb.GuestUserTwo.Id));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonMemberIsRejected()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(londonId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotMember));
            Assert.That(await this.MembersOf(londonId), Has.Length.EqualTo(2));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_OwnerCannotBeRemoved()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(londonId, this.testDb.GuestUser.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.CannotRemoveOwner));
            Assert.That(await this.MembersOf(londonId), Does.Contain(this.testDb.GuestUser.Id));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonOwnerCannotRemove()
        {
            // GuestUser is a member of Uni (owned by GuestUserTwo) and tries to remove its owner.
            int uniId = this.testDb.UniChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(uniId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.MembersOf(uniId), Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.Id,
                this.testDb.GuestUserTwo.Id,
            }));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_InvalidRoomOrUser()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult missingRoom = await this.userService
                .RemoveUserFromRoomAsync(999, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);
            MembershipResult missingUser = await this.userService
                .RemoveUserFromRoomAsync(this.testDb.LondonChatRoom.Id, "no-such-user", this.testDb.GuestUser.Id);

            Assert.That(missingRoom, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(missingUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.CountMemberships(), Is.EqualTo(membershipsBefore));
        }

        private async Task<string[]> MembersOf(int chatRoomId)
        {
            using ApplicationDbContext assertContext = this.CreateAssertContext();
            return await assertContext.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == chatRoomId)
                .Select(cu => cu.ChatUserId)
                .ToArrayAsync();
        }

        private async Task<int> CountMemberships()
        {
            using ApplicationDbContext assertContext = this.CreateAssertContext();
            return await assertContext.ChatRoomsUsers.CountAsync();
        }
    }
}
