using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jimi.Infrastructure.OpenAI
{
    /// <summary>
    /// Chat Completions client for OpenAI and services with an OpenAI-compatible API.
    /// </summary>
    public sealed class OpenAiChatClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _model;
        private bool _disposed;

        public OpenAiChatClient(string apiKey, string model, string baseUrl = "https://api.openai.com/v1/")
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
            ArgumentException.ThrowIfNullOrWhiteSpace(model);
            ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);

            if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/", UriKind.Absolute, out Uri? baseUri) ||
                (baseUri.Scheme != Uri.UriSchemeHttps && baseUri.Scheme != Uri.UriSchemeHttp))
            {
                throw new ArgumentException("The OpenAI API base URL must be an absolute HTTP or HTTPS URL.", nameof(baseUrl));
            }

            _model = model;
            _httpClient = new HttpClient
            {
                BaseAddress = baseUri,
                Timeout = TimeSpan.FromMinutes(5)
            };
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        public async Task<OpenAiChatResult> ChatAsync(
            IReadOnlyList<OpenAiChatTurn> messages,
            IReadOnlyList<OpenAiToolDefinition>? tools = null,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(messages);

            var request = new ChatCompletionRequest
            {
                Model = _model,
                Messages = messages.Select(ToRequestMessage).ToList(),
                Tools = tools is { Count: > 0 } ? tools.Select(ToRequestTool).ToList() : null
            };

            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                "chat/completions",
                request,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                string errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                if (errorBody.Length > 1200)
                {
                    errorBody = errorBody[..1200];
                }

                throw new HttpRequestException(
                    $"OpenAI API request failed with status code {(int)response.StatusCode}: {errorBody}",
                    inner: null,
                    statusCode: response.StatusCode);
            }

            ChatCompletionResponse? completion = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>(
                cancellationToken: cancellationToken);
            ChatCompletionMessage? message = completion?.Choices?.FirstOrDefault()?.Message;
            if (message is null)
            {
                throw new InvalidOperationException("The OpenAI API returned an empty response.");
            }

            IReadOnlyList<OpenAiToolCall> toolCalls = message.ToolCalls is { Count: > 0 }
                ? message.ToolCalls.Select(ToToolCall).ToArray()
                : Array.Empty<OpenAiToolCall>();

            if (string.IsNullOrWhiteSpace(message.Content) && toolCalls.Count == 0)
            {
                throw new InvalidOperationException("The OpenAI API returned an empty response.");
            }

            return new OpenAiChatResult(message.Content, toolCalls);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _httpClient.Dispose();
        }

        private static ChatCompletionRequestMessage ToRequestMessage(OpenAiChatTurn message)
        {
            return new ChatCompletionRequestMessage
            {
                Role = message.Role,
                Content = message.Role == "assistant" && message.ToolCalls is { Count: > 0 } && string.IsNullOrEmpty(message.Content)
                    ? null
                    : message.Content,
                ToolCallId = message.ToolCallId,
                Name = message.Role == "tool" ? null : message.ToolName,
                ToolCalls = message.ToolCalls is { Count: > 0 } ? message.ToolCalls.Select(ToRequestToolCall).ToList() : null
            };
        }

        private static ChatCompletionRequestToolCall ToRequestToolCall(OpenAiToolCall call)
        {
            return new ChatCompletionRequestToolCall
            {
                Id = call.Id,
                Type = "function",
                Function = new ChatCompletionRequestFunctionCall
                {
                    Name = call.Name,
                    Arguments = call.RawArgumentsJson
                }
            };
        }

        private static ChatCompletionRequestTool ToRequestTool(OpenAiToolDefinition tool)
        {
            var properties = new Dictionary<string, ChatCompletionRequestProperty>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, OpenAiToolParameter> parameter in tool.Properties)
            {
                properties[parameter.Key] = new ChatCompletionRequestProperty
                {
                    Type = parameter.Value.Type,
                    Description = parameter.Value.Description
                };
            }

            return new ChatCompletionRequestTool
            {
                Type = "function",
                Function = new ChatCompletionRequestFunction
                {
                    Name = tool.Name,
                    Description = tool.Description,
                    Parameters = new ChatCompletionRequestParameters
                    {
                        Type = "object",
                        Properties = properties,
                        Required = tool.Required.ToList()
                    }
                }
            };
        }

        private static OpenAiToolCall ToToolCall(ChatCompletionResponseToolCall call)
        {
            string name = call.Function?.Name ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidOperationException("The OpenAI API returned a tool call without a function name.");
            }

            string? argumentsJson = call.Function?.Arguments;
            string rawArgumentsJson = string.IsNullOrWhiteSpace(argumentsJson)
                ? "{}"
                : argumentsJson!;

            using JsonDocument document = JsonDocument.Parse(rawArgumentsJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("The OpenAI API returned tool arguments that are not a JSON object.");
            }

            var arguments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                arguments[property.Name] = JsonElementToString(property.Value);
            }

            string? id = string.IsNullOrWhiteSpace(call.Id) ? null : call.Id;
            return new OpenAiToolCall(name, id, arguments, rawArgumentsJson);
        }

        private static string JsonElementToString(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString() ?? string.Empty,
                JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
                _ => element.ToString()
            };
        }

        private sealed class ChatCompletionRequest
        {
            [JsonPropertyName("model")]
            public string Model { get; set; } = "";

            [JsonPropertyName("messages")]
            public List<ChatCompletionRequestMessage> Messages { get; set; } = new();

            [JsonPropertyName("tools")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public List<ChatCompletionRequestTool>? Tools { get; set; }
        }

        private sealed class ChatCompletionRequestMessage
        {
            [JsonPropertyName("role")]
            public string Role { get; set; } = "";

            [JsonPropertyName("content")]
            public string? Content { get; set; } = "";

            [JsonPropertyName("name")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string? Name { get; set; }

            [JsonPropertyName("tool_call_id")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string? ToolCallId { get; set; }

            [JsonPropertyName("tool_calls")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public List<ChatCompletionRequestToolCall>? ToolCalls { get; set; }
        }

        private sealed class ChatCompletionRequestToolCall
        {
            [JsonPropertyName("id")]
            public string Id { get; set; } = "";

            [JsonPropertyName("type")]
            public string Type { get; set; } = "function";

            [JsonPropertyName("function")]
            public ChatCompletionRequestFunctionCall Function { get; set; } = new();
        }

        private sealed class ChatCompletionRequestFunctionCall
        {
            [JsonPropertyName("name")]
            public string Name { get; set; } = "";

            [JsonPropertyName("arguments")]
            public string Arguments { get; set; } = "{}";
        }

        private sealed class ChatCompletionRequestTool
        {
            [JsonPropertyName("type")]
            public string Type { get; set; } = "function";

            [JsonPropertyName("function")]
            public ChatCompletionRequestFunction Function { get; set; } = new();
        }

        private sealed class ChatCompletionRequestFunction
        {
            [JsonPropertyName("name")]
            public string Name { get; set; } = "";

            [JsonPropertyName("description")]
            public string Description { get; set; } = "";

            [JsonPropertyName("parameters")]
            public ChatCompletionRequestParameters Parameters { get; set; } = new();
        }

        private sealed class ChatCompletionRequestParameters
        {
            [JsonPropertyName("type")]
            public string Type { get; set; } = "object";

            [JsonPropertyName("properties")]
            public Dictionary<string, ChatCompletionRequestProperty> Properties { get; set; } = new();

            [JsonPropertyName("required")]
            public List<string> Required { get; set; } = new();
        }

        private sealed class ChatCompletionRequestProperty
        {
            [JsonPropertyName("type")]
            public string Type { get; set; } = "string";

            [JsonPropertyName("description")]
            public string Description { get; set; } = "";
        }

        private sealed class ChatCompletionResponse
        {
            [JsonPropertyName("choices")]
            public List<ChatCompletionChoice>? Choices { get; set; }
        }

        private sealed class ChatCompletionChoice
        {
            [JsonPropertyName("message")]
            public ChatCompletionMessage? Message { get; set; }
        }

        private sealed class ChatCompletionMessage
        {
            [JsonPropertyName("content")]
            public string? Content { get; set; }

            [JsonPropertyName("tool_calls")]
            public List<ChatCompletionResponseToolCall>? ToolCalls { get; set; }
        }

        private sealed class ChatCompletionResponseToolCall
        {
            [JsonPropertyName("id")]
            public string? Id { get; set; }

            [JsonPropertyName("function")]
            public ChatCompletionResponseFunctionCall? Function { get; set; }
        }

        private sealed class ChatCompletionResponseFunctionCall
        {
            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("arguments")]
            public string? Arguments { get; set; }
        }
    }
}

namespace Jimi.Infrastructure.OpenAI
{
    public sealed class OpenAiChatTurn
    {
        public OpenAiChatTurn(
            string role,
            string content,
            IReadOnlyList<OpenAiToolCall>? toolCalls = null,
            string? toolName = null,
            string? toolCallId = null)
        {
            Role = role;
            Content = content ?? string.Empty;
            ToolCalls = toolCalls ?? Array.Empty<OpenAiToolCall>();
            ToolName = toolName;
            ToolCallId = toolCallId;
        }

        public string Role { get; }
        public string Content { get; }
        public IReadOnlyList<OpenAiToolCall> ToolCalls { get; }
        public string? ToolName { get; }
        public string? ToolCallId { get; }
    }

    public sealed class OpenAiToolCall
    {
        public OpenAiToolCall(
            string name,
            string? id,
            IReadOnlyDictionary<string, string> arguments,
            string rawArgumentsJson)
        {
            Name = name;
            Id = string.IsNullOrWhiteSpace(id) ? $"call_{Guid.NewGuid():N}" : id;
            Arguments = arguments;
            RawArgumentsJson = rawArgumentsJson;
        }

        public string Name { get; }
        public string Id { get; }
        public IReadOnlyDictionary<string, string> Arguments { get; }
        public string RawArgumentsJson { get; }
    }

    public sealed class OpenAiToolDefinition
    {
        public OpenAiToolDefinition(
            string name,
            string description,
            IReadOnlyDictionary<string, OpenAiToolParameter> properties,
            IReadOnlyList<string> required)
        {
            Name = name;
            Description = description;
            Properties = properties;
            Required = required;
        }

        public string Name { get; }
        public string Description { get; }
        public IReadOnlyDictionary<string, OpenAiToolParameter> Properties { get; }
        public IReadOnlyList<string> Required { get; }
    }

    public sealed class OpenAiToolParameter
    {
        public OpenAiToolParameter(string type, string description)
        {
            Type = type;
            Description = description;
        }

        public string Type { get; }
        public string Description { get; }
    }

    public sealed class OpenAiChatResult
    {
        public OpenAiChatResult(string? content, IReadOnlyList<OpenAiToolCall> toolCalls)
        {
            Content = content;
            ToolCalls = toolCalls;
        }

        public string? Content { get; }
        public IReadOnlyList<OpenAiToolCall> ToolCalls { get; }
    }
}
