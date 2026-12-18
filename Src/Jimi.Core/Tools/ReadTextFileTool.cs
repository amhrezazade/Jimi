using Jimi.Core.Agent;

namespace Jimi.Core.Tools
{
    public sealed class ReadTextFileTool : ITool
    {
        public string Name => "read_text_file";

        public string Description =>
            "Reads and returns all text from a file without changing its contents. " +
            "Provide the file path, such as C:/file.txt.";

        public IReadOnlyList<ToolParameter> Parameters { get; } =
        [
            new ToolParameter(
                name: "file_path",
                type: "string",
                description: "The path of the text file to read.",
                required: true)
        ];

        public async Task<ToolResult> ExecuteAsync(
            ToolCall toolCall,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(toolCall);

            if (!string.Equals(toolCall.Name, Name, StringComparison.OrdinalIgnoreCase))
            {
                return ToolResult.Failure(
                    $"ReadTextFileTool cannot execute tool '{toolCall.Name}'.");
            }

            if (!toolCall.Arguments.TryGetValue("file_path", out string? filePath) ||
                string.IsNullOrWhiteSpace(filePath))
            {
                return ToolResult.Failure("Missing required argument 'file_path'.");
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(filePath);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return ToolResult.Failure($"The file path '{filePath}' is invalid: {ex.Message}");
            }

            if (!File.Exists(fullPath))
            {
                return ToolResult.Failure($"The file '{filePath}' does not exist or cannot be accessed.");
            }

            try
            {
                string content = await File.ReadAllTextAsync(fullPath, cancellationToken);
                return ToolResult.Success(content);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
                                       ArgumentException or NotSupportedException or System.Security.SecurityException)
            {
                return ToolResult.Failure($"Could not read file '{filePath}': {ex.Message}");
            }
        }
    }
}
