using Jimi.Infrastructure.Ollama;

namespace Jimi.Core.Chat
{
    public sealed class ChatClient : IChatClient, IDisposable
    {
        private readonly OllamaChatClient _ollama = new();

        public async Task<ChatMessage> ChatAsync(
            IReadOnlyList<ChatMessage> messages,
            CancellationToken cancellationToken = default)
        {
            var turns = messages
                .Select(message => new OllamaChatTurn(message.Role, message.Content))
                .ToList();

            string content = await _ollama.ChatAsync(turns, cancellationToken);
            return new ChatMessage("assistant", content);
        }

        public void Dispose()
        {
            _ollama.Dispose();
        }
    }
}
