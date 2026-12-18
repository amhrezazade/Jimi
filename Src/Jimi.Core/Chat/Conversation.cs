using Jimi.Core.Agent;

namespace Jimi.Core.Chat
{
    public sealed class Conversation
    {
        private readonly List<ChatMessage> _messages = new();

        public void AddSystemMessage(string content)
        {
            AddMessage(new ChatMessage("system", content));
        }

        public void AddUserMessage(string content)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(content);
            AddMessage(new ChatMessage("user", content));
        }

        public void AddAssistantMessage(string content)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(content);
            AddMessage(new ChatMessage("assistant", content));
        }

        public void AddAssistantToolCalls(string? content, IReadOnlyList<ToolCall> toolCalls)
        {
            ArgumentNullException.ThrowIfNull(toolCalls);
            if (toolCalls.Count == 0)
            {
                throw new ArgumentException("At least one tool call is required.", nameof(toolCalls));
            }

            AddMessage(new ChatMessage("assistant", content ?? string.Empty, toolCalls));
        }

        public void AddToolResultMessage(string toolName, string content, string? toolCallId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(toolName);
            AddMessage(new ChatMessage(
                "tool",
                content ?? string.Empty,
                toolName: toolName,
                toolCallId: toolCallId));
        }

        public IReadOnlyList<ChatMessage> GetMessages()
        {
            return _messages.ToArray();
        }

        public void Clear()
        {
            _messages.Clear();
        }

        private void AddMessage(ChatMessage message)
        {
            _messages.Add(message);
        }
    }
}
