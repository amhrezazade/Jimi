namespace Jimi.Core.Chat
{
    public interface IChatClient
    {
        Task<ChatMessage> ChatAsync(IReadOnlyList<ChatMessage> messages, CancellationToken cancellationToken = default);
    }
}
