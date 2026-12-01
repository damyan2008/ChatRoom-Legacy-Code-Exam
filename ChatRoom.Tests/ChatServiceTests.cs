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
    [TestFixture]
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            // Arrange
            this.dbContext.Messages.AddRange(
                new Message { Content = "First", ChatRoomId = this.testDb.LondonChatRoom.Id, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Second", ChatRoomId = this.testDb.LondonChatRoom.Id, OwnerId = this.testDb.GuestUserTwo.Id },
                new Message { Content = "Other room", ChatRoomId = this.testDb.UniChatRoom.Id, OwnerId = this.testDb.GuestUser.Id });
            await this.dbContext.SaveChangesAsync();

            // Act
            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(details, Is.Not.Null);
            Assert.That(details.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(details.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(details.CurrentUser, Is.EqualTo(this.testDb.GuestUser.UserName));
            Assert.That(details.Members, Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.UserName,
                this.testDb.GuestUserTwo.UserName,
            }));
            Assert.That(details.Messages.Select(m => m.Content), Is.EqualTo(new[] { "First", "Second" }));
            Assert.That(details.Messages.Select(m => m.Owner), Is.EqualTo(new[]
            {
                this.testDb.GuestUser.UserName,
                this.testDb.GuestUserTwo.UserName,
            }));
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsNullForMissingRoom()
        {
            ChatRoomViewModel details = await this.chatService.GetChatDetailsAsync(999, this.testDb.GuestUser.Id);

            Assert.That(details, Is.Null);
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsNameAndOwner()
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(this.testDb.UniChatRoom.Id);

            Assert.That(room, Is.Not.Null);
            Assert.That(room.Id, Is.EqualTo(this.testDb.UniChatRoom.Id));
            Assert.That(room.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            Assert.That(room.Owner, Is.EqualTo(this.testDb.GuestUserTwo.Id));
            Assert.That(await this.chatService.GetChatRoomAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_ExistsIsOwnerIsMember_ReturnCorrectFlags()
        {
            int londonId = this.testDb.LondonChatRoom.Id;

            Assert.That(await this.chatService.ExistsAsync(londonId), Is.True);
            Assert.That(await this.chatService.ExistsAsync(999), Is.False);

            Assert.That(await this.chatService.IsOwnerAsync(londonId, this.testDb.GuestUser.Id), Is.True);
            Assert.That(await this.chatService.IsOwnerAsync(londonId, this.testDb.GuestUserTwo.Id), Is.False);

            Assert.That(await this.chatService.IsMemberAsync(londonId, this.testDb.GuestUserTwo.Id), Is.True);
            Assert.That(await this.chatService.IsMemberAsync(londonId, this.testDb.UserMaria.Id), Is.False);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            // Arrange
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();
            ChatRoomFormModel model = new ChatRoomFormModel { Name = "Maria's room" };

            // Act
            int newRoomId = await this.chatService.SaveChatRoomAsync(model, this.testDb.UserMaria.Id);

            // Assert
            using ApplicationDbContext assertContext = this.CreateAssertContext();
            Assert.That(await assertContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore + 1));

            Data.ChatRoom saved = await assertContext.ChatRooms
                .Include(c => c.Members)
                .SingleAsync(c => c.Id == newRoomId);
            Assert.That(saved.Name, Is.EqualTo("Maria's room"));
            Assert.That(saved.OwnerId, Is.EqualTo(this.testDb.UserMaria.Id));
            Assert.That(saved.Members.Select(m => m.ChatUserId), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            // Arrange
            int londonId = this.testDb.LondonChatRoom.Id;
            this.dbContext.Messages.Add(new Message
            {
                Content = "To be deleted",
                ChatRoomId = londonId,
                OwnerId = this.testDb.GuestUser.Id,
            });
            await this.dbContext.SaveChangesAsync();

            // Act
            bool deleted = await this.chatService.DeleteChatRoomAsync(londonId);

            // Assert
            Assert.That(deleted, Is.True);

            using ApplicationDbContext assertContext = this.CreateAssertContext();
            Assert.That(await assertContext.ChatRooms.AnyAsync(c => c.Id == londonId), Is.False);
            Assert.That(await assertContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == londonId), Is.False);
            Assert.That(await assertContext.Messages.AnyAsync(m => m.ChatRoomId == londonId), Is.False);

            // The other room and its memberships are untouched.
            int uniId = this.testDb.UniChatRoom.Id;
            Assert.That(await assertContext.ChatRooms.AnyAsync(c => c.Id == uniId), Is.True);
            Assert.That(await assertContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == uniId), Is.EqualTo(2));
        }

        [Test]
        public async Task Test_DeleteChatRoom_ReturnsFalseForMissingRoom()
        {
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();

            bool deleted = await this.chatService.DeleteChatRoomAsync(999);

            Assert.That(deleted, Is.False);
            using ApplicationDbContext assertContext = this.CreateAssertContext();
            Assert.That(await assertContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore));
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            // Arrange
            int uniId = this.testDb.UniChatRoom.Id;
            ChatRoomFormModel model = new ChatRoomFormModel { Name = "Renamed room" };

            // Act
            bool edited = await this.chatService.EditChatRoomAsync(uniId, model);

            // Assert
            Assert.That(edited, Is.True);

            using ApplicationDbContext assertContext = this.CreateAssertContext();
            Data.ChatRoom room = await assertContext.ChatRooms.SingleAsync(c => c.Id == uniId);
            Assert.That(room.Name, Is.EqualTo("Renamed room"));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));

            Data.ChatRoom other = await assertContext.ChatRooms.SingleAsync(c => c.Id == this.testDb.LondonChatRoom.Id);
            Assert.That(other.Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
        }

        [Test]
        public async Task Test_EditChatRoom_ReturnsFalseForMissingRoom()
        {
            bool edited = await this.chatService.EditChatRoomAsync(999, new ChatRoomFormModel { Name = "Nope" });

            Assert.That(edited, Is.False);
            Assert.That(await this.dbContext.ChatRooms.AnyAsync(c => c.Name == "Nope"), Is.False);
        }
    }
}
