using System.Text.Json;
using Jimi.Core.Agent;
using Jimi.Core.Tools;
using Jimi.Infrastructure.OpenAI;

namespace Jimi.Core.Chat
{
    public sealed class OpenAiChatAdapter : IChatClient, IDisposable
    {
        private readonly OpenAiChatClient _client;

        public OpenAiChatAdapter(OpenAiChatClient client)
        {
            ArgumentNullException.ThrowIfNull(client);
            _client = client;
        }

        public async Task<ChatResponse> ChatAsync(
            IReadOnlyList<ChatMessage> messages,
            IReadOnlyList<ITool>? tools = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(messages);

            var turns = messages.Select(ToOpenAiTurn).ToArray();
            IReadOnlyList<OpenAiToolDefinition>? definitions = tools is { Count: > 0 }
                ? tools.Select(ToOpenAiTool).ToArray()
                : null;

            OpenAiChatResult result = await _client.ChatAsync(turns, definitions, cancellationToken);
            IReadOnlyList<ToolCall> toolCalls = result.ToolCalls
                .Select(call => new ToolCall(
                    call.Name,
                    call.Arguments,
                    call.Id,
                    call.RawArgumentsJson))
                .ToArray();

            return new ChatResponse(result.Content, toolCalls);
        }

        public void Dispose()
        {
            _client.Dispose();
        }

        private static OpenAiChatTurn ToOpenAiTurn(ChatMessage message)
        {
            IReadOnlyList<OpenAiToolCall>? toolCalls = message.HasToolCalls
                ? message.ToolCalls.Select(call => new OpenAiToolCall(
                    call.Name,
                    call.Id,
                    call.Arguments,
                    call.RawArgumentsJson ?? JsonSerializer.Serialize(call.Arguments))).ToArray()
                : null;

            return new OpenAiChatTurn(
                message.Role,
                message.Content,
                toolCalls,
                message.ToolName,
                message.ToolCallId);
        }

        private static OpenAiToolDefinition ToOpenAiTool(ITool tool)
        {
            var properties = new Dictionary<string, OpenAiToolParameter>(StringComparer.Ordinal);
            var required = new List<string>();

            foreach (ToolParameter parameter in tool.Parameters)
            {
                properties[parameter.Name] = new OpenAiToolParameter(parameter.Type, parameter.Description);
                if (parameter.Required)
                {
                    required.Add(parameter.Name);
                }
            }

            return new OpenAiToolDefinition(tool.Name, tool.Description, properties, required);
        }
    }
}
