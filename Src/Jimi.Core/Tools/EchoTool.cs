using Jimi.Core.Agent;

namespace Jimi.Core.Tools
{
    public sealed class EchoTool : ITool
    {
        public string Name => "echo";

        public string Description =>
            "Echoes the provided text back unchanged. Use when the user asks to echo text.";

        public IReadOnlyList<ToolParameter> Parameters { get; } =
        [
            new ToolParameter(
                name: "text",
                type: "string",
                description: "The text to echo back unchanged.",
                required: true)
        ];

        public Task<ToolResult> ExecuteAsync(
            ToolCall toolCall,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(toolCall);

            if (!string.Equals(toolCall.Name, Name, StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(
                    ToolResult.Failure($"EchoTool cannot execute tool '{toolCall.Name}'."));
            }

            if (!toolCall.Arguments.TryGetValue("text", out string? text) ||
                string.IsNullOrWhiteSpace(text))
            {
                return Task.FromResult(
                    ToolResult.Failure("Missing required argument 'text'."));
            }

            return Task.FromResult(ToolResult.Success(text));
        }
    }
}
