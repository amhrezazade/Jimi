using Jimi.Core.Chat;
using Jimi.Core.Tools;

namespace Jimi.Core.Agent
{
    public sealed class JimiAgent : IDisposable
    {
        public const int DefaultMaximumToolIterations = 10;

        private const string SystemPrompt =
            @"You are Jimi Agent. before ask anything from user, try collect information from tools available first. trust tool results 100%";

        private readonly IChatClient _chatClient;
        private readonly ToolRegistry _toolRegistry;
        private readonly Conversation _conversation = new();
        private readonly SemaphoreSlim _sendLock = new(1, 1);
        private readonly int _maximumToolIterations;
        private bool _systemPromptAdded;

        public JimiAgent(
            IChatClient chatClient,
            ToolRegistry toolRegistry,
            int maximumToolIterations = DefaultMaximumToolIterations)
        {
            ArgumentNullException.ThrowIfNull(chatClient);
            ArgumentNullException.ThrowIfNull(toolRegistry);

            if (maximumToolIterations < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maximumToolIterations),
                    "Maximum tool iterations must be at least 1.");
            }

            _chatClient = chatClient;
            _toolRegistry = toolRegistry;
            _maximumToolIterations = maximumToolIterations;
        }

        public int MaximumToolIterations => _maximumToolIterations;

        public async Task<string> RunAsync(
            string prompt,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(prompt);

            await _sendLock.WaitAsync(cancellationToken);
            try
            {
                EnsureSystemPrompt();
                _conversation.AddUserMessage(prompt);

                IReadOnlyList<ITool> tools = _toolRegistry.GetAll();

                for (int iteration = 0; ; iteration++)
                {
                    ChatResponse response = await _chatClient.ChatAsync(
                        _conversation.GetMessages(),
                        tools,
                        cancellationToken);

                    if (!response.HasToolCalls)
                    {
                        string responseContent = RemoveLeadingThinkingBlock(response.Content ?? string.Empty);
                        string content = string.IsNullOrWhiteSpace(responseContent)
                            ? "I did not receive a response."
                            : responseContent;

                        _conversation.AddAssistantMessage(content);
                        return content;
                    }

                    if (iteration >= _maximumToolIterations)
                    {
                        const string limitMessage =
                            "I stopped because the maximum number of tool iterations was reached.";
                        _conversation.AddAssistantMessage(limitMessage);
                        return limitMessage;
                    }

                    _conversation.AddAssistantToolCalls(
                        RemoveLeadingThinkingBlock(response.Content ?? string.Empty),
                        response.ToolCalls);

                    foreach (ToolCall toolCall in response.ToolCalls)
                    {
                        ToolResult result = await ExecuteToolAsync(toolCall, cancellationToken);
                        _conversation.AddToolResultMessage(
                            toolCall.Name,
                            result.ToLlmContent(),
                            toolCall.Id);
                    }
                }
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
                _systemPromptAdded = false;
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

        private void EnsureSystemPrompt()
        {
            if (_systemPromptAdded || _toolRegistry.GetAll().Count == 0)
            {
                return;
            }

            _conversation.AddSystemMessage(SystemPrompt);
            _systemPromptAdded = true;
        }

        private static string RemoveLeadingThinkingBlock(string content)
        {
            const string openingTag = "<think>";
            const string closingTag = "</think>";

            int openingIndex = content.IndexOf(openingTag, StringComparison.OrdinalIgnoreCase);
            if (openingIndex < 0 || !string.IsNullOrWhiteSpace(content[..openingIndex]))
            {
                return content;
            }

            int closingIndex = content.IndexOf(
                closingTag,
                openingIndex + openingTag.Length,
                StringComparison.OrdinalIgnoreCase);

            return closingIndex < 0
                ? content[..openingIndex]
                : content[..openingIndex] + content[(closingIndex + closingTag.Length)..];
        }

        private async Task<ToolResult> ExecuteToolAsync(
            ToolCall toolCall,
            CancellationToken cancellationToken)
        {
            if (!_toolRegistry.TryGet(toolCall.Name, out ITool? tool) || tool is null)
            {
                return ToolResult.Failure($"Unknown tool '{toolCall.Name}'.");
            }

            try
            {
                return await tool.ExecuteAsync(toolCall, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return ToolResult.Failure($"Tool '{toolCall.Name}' failed: {ex.Message}");
            }
        }
    }
}
