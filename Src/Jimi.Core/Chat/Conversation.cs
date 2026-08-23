namespace Jimi.Core.Chat
{
    public sealed class Conversation
    {
        private readonly List<ChatMessage> _messages = new();

        public void AddUserMessage(string content)
        {
            AddMessage("user", content);
        }

        public void AddAssistantMessage(string content)
        {
            AddMessage("assistant", content);
        }

        public IReadOnlyList<ChatMessage> GetMessages()
        {
            return _messages.ToArray();
        }

        public void Clear()
        {
            _messages.Clear();
        }

        private void AddMessage(string role, string content)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(content);
            _messages.Add(new ChatMessage(role, content));
        }
    }
}
