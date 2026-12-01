using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            // Arrange
            int messagesBefore = await this.dbContext.Messages.CountAsync();
            int uniId = this.testDb.UniChatRoom.Id;

            // Act
            int messageId = await this.messageService
                .SaveMessageAsync(uniId, this.testDb.GuestUser.Id, "Hello, university!");

            // Assert
            using ApplicationDbContext assertContext = this.CreateAssertContext();
            Assert.That(await assertContext.Messages.CountAsync(), Is.EqualTo(messagesBefore + 1));

            Message saved = await assertContext.Messages.SingleAsync(m => m.Id == messageId);
            Assert.That(saved.Content, Is.EqualTo("Hello, university!"));
            Assert.That(saved.ChatRoomId, Is.EqualTo(uniId));
            Assert.That(saved.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
        }
    }
}
