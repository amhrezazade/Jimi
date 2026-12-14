using System.Text.Json;
using Jimi.Core.Agent;
using Jimi.Core.Tools;
using Jimi.Infrastructure.Ollama;

namespace Jimi.Core.Chat
{
    public sealed class ChatClient : IChatClient, IDisposable
    {
        private readonly OllamaChatClient _ollama;

        public ChatClient(
            string ollamaBaseUrl = "http://localhost:11434",
            string ollamaModel = "lfm2.5:8b")
        {
            _ollama = new OllamaChatClient(ollamaBaseUrl, ollamaModel);
        }

        public async Task<ChatResponse> ChatAsync(
            IReadOnlyList<ChatMessage> messages,
            IReadOnlyList<ITool>? tools = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(messages);

            var turns = messages.Select(ToOllamaTurn).ToList();
            IReadOnlyList<OllamaToolDefinition>? ollamaTools =
                tools is { Count: > 0 } ? tools.Select(ToOllamaTool).ToList() : null;

            OllamaChatResult result = await _ollama.ChatAsync(turns, ollamaTools, cancellationToken);

            IReadOnlyList<ToolCall> toolCalls = result.ToolCalls
                .Select(ToToolCall)
                .ToArray();

            return new ChatResponse(result.Content, toolCalls);
        }

        public void Dispose()
        {
            _ollama.Dispose();
        }

        private static OllamaChatTurn ToOllamaTurn(ChatMessage message)
        {
            IReadOnlyList<OllamaToolCall>? toolCalls = null;
            if (message.HasToolCalls)
            {
                toolCalls = message.ToolCalls
                    .Select(call => new OllamaToolCall(
                        call.Name,
                        call.Arguments.ToDictionary(
                            pair => pair.Key,
                            pair => pair.Value,
                            StringComparer.Ordinal)))
                    .ToArray();
            }

            return new OllamaChatTurn(
                message.Role,
                message.Content,
                toolCalls,
                message.ToolName);
        }

        private static OllamaToolDefinition ToOllamaTool(ITool tool)
        {
            var properties = new Dictionary<string, OllamaToolParameter>(StringComparer.Ordinal);
            var required = new List<string>();

            foreach (ToolParameter parameter in tool.Parameters)
            {
                properties[parameter.Name] = new OllamaToolParameter(
                    parameter.Type,
                    parameter.Description);

                if (parameter.Required)
                {
                    required.Add(parameter.Name);
                }
            }

            return new OllamaToolDefinition(
                tool.Name,
                tool.Description,
                properties,
                required);
        }

        private static ToolCall ToToolCall(OllamaToolCall call)
        {
            var arguments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (KeyValuePair<string, JsonElement> pair in call.Arguments)
            {
                arguments[pair.Key] = JsonElementToString(pair.Value);
            }

            return new ToolCall(call.Name, arguments);
        }

        private static string JsonElementToString(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString() ?? string.Empty,
                JsonValueKind.Null => string.Empty,
                JsonValueKind.Undefined => string.Empty,
                _ => element.ToString()
            };
        }
    }
}
