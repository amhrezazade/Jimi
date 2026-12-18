using Jimi.Core.Agent;

namespace Jimi.Core.Tools
{
    public interface ITool
    {
        string Name { get; }

        string Description { get; }

        IReadOnlyList<ToolParameter> Parameters { get; }

        Task<ToolResult> ExecuteAsync(
            ToolCall toolCall,
            CancellationToken cancellationToken = default);
    }
}
