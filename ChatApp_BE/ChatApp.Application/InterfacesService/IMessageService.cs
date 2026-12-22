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

        Task<bool> ConfirmUpload(
            Guid RoomId,
            string ObjectKey,
            string OriginalFileName,
            string ContentType,
            long FileSize,
            MessageMediaType MediaType,
            string? Caption = null
        );

        public enum MessageMediaType
        {
            Text = 0,
            Image = 1,
            Document = 2,
            Video = 3
        }
    }
}