using Jimi.Core.Agent;

namespace Jimi.Core.Chat
{
    public sealed class ChatResponse
    {
        public ChatResponse(string? content, IReadOnlyList<ToolCall>? toolCalls = null)
        {
            Content = content;
            ToolCalls = toolCalls ?? Array.Empty<ToolCall>();
        }

        public string? Content { get; }

        public IReadOnlyList<ToolCall> ToolCalls { get; }

        public bool HasToolCalls => ToolCalls.Count > 0;
    }
}
