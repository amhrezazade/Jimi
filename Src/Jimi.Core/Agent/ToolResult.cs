namespace Jimi.Core.Agent
{
    public sealed class ToolResult
    {
        private ToolResult(bool isSuccess, string content, string? error)
        {
            IsSuccess = isSuccess;
            Content = content;
            Error = error;
        }

        public bool IsSuccess { get; }

        public string Content { get; }

        public string? Error { get; }

        public string ToLlmContent()
        {
            return IsSuccess ? Content : (Error ?? "Tool execution failed.");
        }

        public static ToolResult Success(string content)
        {
            return new ToolResult(true, content ?? string.Empty, error: null);
        }

        public static ToolResult Failure(string error)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(error);
            return new ToolResult(false, content: string.Empty, error);
        }
    }
}
