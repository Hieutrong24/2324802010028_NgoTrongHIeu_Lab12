using ASC.Business.Interfaces;
using ASC.DataAccess.Repository;
using ASC.Model;

namespace ASC.Business.Operations
{
    public class ChatMessageOperations : IChatMessageOperations
    {
        private readonly IUnitOfWork _unitOfWork;

        public ChatMessageOperations(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Task<List<ChatMessage>> GetMessagesByServiceRequestIdAsync(
            string serviceRequestId,
            int take = 100)
        {
            var messages = _unitOfWork.ChatMessageRepository
                .GetAll()
                .Where(x => !x.IsDeleted && x.ServiceRequestId == serviceRequestId)
                .OrderByDescending(x => x.SentAtUtc)
                .Take(take)
                .OrderBy(x => x.SentAtUtc)
                .ToList();

            return Task.FromResult(messages);
        }

        public async Task<ChatMessage> CreateMessageAsync(
            string serviceRequestId,
            string senderUserId,
            string senderEmail,
            string senderDisplayName,
            string message)
        {
            var chatMessage = new ChatMessage
            {
                Id = Guid.NewGuid().ToString(),
                ServiceRequestId = serviceRequestId,
                SenderUserId = senderUserId,
                SenderEmail = senderEmail,
                SenderDisplayName = senderDisplayName,
                Message = message,
                SentAtUtc = DateTime.UtcNow,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = senderEmail,
                IsDeleted = false
            };

            await _unitOfWork.ChatMessageRepository.AddAsync(chatMessage);
            await _unitOfWork.SaveAsync();

            return chatMessage;
        }
    }
}
