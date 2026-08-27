namespace Jimi.Core.Chat
{
    /// <summary>
    /// Simple chat helper kept for Stage 4 compatibility.
    /// Prefer <see cref="Agent.JimiAgent"/> for application entry points.
    /// </summary>
    public sealed class JimiChatService : IDisposable
    {
        private readonly IChatClient _chatClient;
        private readonly Conversation _conversation = new();
        private readonly SemaphoreSlim _sendLock = new(1, 1);

        public JimiChatService(IChatClient chatClient)
        {
            _chatClient = chatClient;
        }

        public async Task<string> SendMessageAsync(
            string prompt,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(prompt);

            await _sendLock.WaitAsync(cancellationToken);
            try
            {
                _conversation.AddUserMessage(prompt);

                ChatResponse reply = await _chatClient.ChatAsync(
                    _conversation.GetMessages(),
                    tools: null,
                    cancellationToken);

                string content = string.IsNullOrWhiteSpace(reply.Content)
                    ? "I did not receive a response."
                    : reply.Content!;

                _conversation.AddAssistantMessage(content);
                return content;
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public void ClearConversation()
        {
            _sendLock.Wait();
            try
            {
                _conversation.Clear();
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public void Dispose()
        {
            _sendLock.Dispose();
            if (_chatClient is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}
