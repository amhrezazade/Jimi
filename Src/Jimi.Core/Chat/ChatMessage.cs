using Jimi.Core.Agent;

namespace Jimi.Core.Chat
{
    public sealed class ChatMessage
    {
        public ChatMessage(
            string role,
            string content,
            IReadOnlyList<ToolCall>? toolCalls = null,
            string? toolName = null,
            string? toolCallId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(role);

            Role = role;
            Content = content ?? string.Empty;
            ToolCalls = toolCalls ?? Array.Empty<ToolCall>();
            ToolName = toolName;
            ToolCallId = toolCallId;
        }

        public string Role { get; }

        public string Content { get; }

        public IReadOnlyList<ToolCall> ToolCalls { get; }

        public string? ToolName { get; }

        public string? ToolCallId { get; }

        public bool HasToolCalls => ToolCalls.Count > 0;
    }
}
