using ChatApp.Application.DTOs.Message;

namespace ChatApp.Application.InterfacesService
{
    public interface IMessageService
    {
        Task<MessageDTO> SendMessageAsync(long conversationId, MessageDTO message);

        Task<MessagePageResultDTO> GetMessagesAsync(
            long conversationId,
            long userId,
            int limit,
            DateTime? cursorCreatedAt,
            long? cursorMessageId,
            string direction = "older");

        Task<MessageSearchPageResultDTO> SearchMessagesAsync(
            long conversationId,
            long userId,
            string keyword,
            int limit,
            DateTime? cursorCreatedAt,
            long? cursorMessageId);

        Task<MessageAroundResultDTO> GetMessagesAroundAsync(
            long conversationId,
            long userId,
            long messageId,
            int limit);

        Task<PresignedUploadResponse> GetPresignUpload(
            long userId,
            long conversationId,
            string fileName,
            string contentType,
            long fileSize
        );

        Task<MessageDTO> ConfirmUpload(
            long userId,
            long conversationId,
            ConfirmAndSendMediaMessageRequest request
        );

        Task<List<RefreshedMediaUrlDTO>> RefreshMediaUrlsAsync(
            long userId,
            long conversationId,
            IEnumerable<long>? messageIds
        );


    }
}