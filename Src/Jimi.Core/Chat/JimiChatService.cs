namespace Jimi.Core.Chat
{
    public sealed class JimiChatService : IDisposable
    {
        private readonly IChatClient _chatClient;
        private readonly Conversation _conversation = new();
        private readonly SemaphoreSlim _sendLock = new(1, 1);

        public JimiChatService(IChatClient chatClient)
        {
            _chatClient = chatClient;
        }

        public async Task<string> SendMessageAsync(string prompt, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(prompt);

            await _sendLock.WaitAsync(cancellationToken);
            try
            {
                _conversation.AddUserMessage(prompt);

                ChatMessage reply = await _chatClient.ChatAsync(
                    _conversation.GetMessages(),
                    cancellationToken);

                _conversation.AddAssistantMessage(reply.Content);
                return reply.Content;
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
