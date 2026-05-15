using ASC.Model;

namespace ASC.Business.Interfaces
{
    public interface IChatMessageOperations
    {
        Task<List<ChatMessage>> GetMessagesByServiceRequestIdAsync(
            string serviceRequestId,
            int take = 100);

        Task<ChatMessage> CreateMessageAsync(
            string serviceRequestId,
            string senderUserId,
            string senderEmail,
            string senderDisplayName,
            string message);
    }
}
