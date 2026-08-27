using Jimi.Core.Tools;

namespace Jimi.Core.Chat
{
    public interface IChatClient
    {
        Task<ChatResponse> ChatAsync(
            IReadOnlyList<ChatMessage> messages,
            IReadOnlyList<ITool>? tools = null,
            CancellationToken cancellationToken = default);
    }
}
