using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jimi.Infrastructure.Ollama
{
    public sealed class OllamaChatClient : IDisposable
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly HttpClient _httpClient;
        private readonly string _chatUrl;
        private readonly string _modelName;
        private bool _modelSupportsTools = true;

        public OllamaChatClient(
            string baseUrl = "http://localhost:11434",
            string modelName = "lfm2.5:8b")
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
            ArgumentException.ThrowIfNullOrWhiteSpace(modelName);

            if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/", UriKind.Absolute, out Uri? baseUri) ||
                (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("The Ollama base URL must be an absolute HTTP or HTTPS URL.", nameof(baseUrl));
            }

            _chatUrl = new Uri(baseUri, "api/chat").ToString();
            _modelName = modelName;
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(5)
            };
        }

        public async Task<OllamaChatResult> ChatAsync(
            IReadOnlyList<OllamaChatTurn> messages,
            IReadOnlyList<OllamaToolDefinition>? tools = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(messages);

            bool includeTools = _modelSupportsTools && tools is { Count: > 0 };
            OllamaChatResult result = await SendAsync(messages, includeTools ? tools : null, cancellationToken);

            if (includeTools && result.ToolsUnsupported)
            {
                _modelSupportsTools = false;
                result = await SendAsync(messages, tools: null, cancellationToken);
            }

            if (result.ToolsUnsupported)
            {
                throw new InvalidOperationException(
                    $"Model '{_modelName}' does not support tools.");
            }

            if (string.IsNullOrWhiteSpace(result.Content) && result.ToolCalls.Count == 0)
            {
                throw new InvalidOperationException("Ollama returned an empty response.");
            }

            return result;
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }

        private async Task<OllamaChatResult> SendAsync(
            IReadOnlyList<OllamaChatTurn> messages,
            IReadOnlyList<OllamaToolDefinition>? tools,
            CancellationToken cancellationToken)
        {
            var request = new OllamaChatRequest
            {
                Model = _modelName,
                Stream = false,
                Messages = messages.Select(ToRequestMessage).ToList(),
                Tools = tools?.Select(ToRequestTool).ToList()
            };

            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                _chatUrl,
                request,
                SerializerOptions,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                string errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                if (IsToolsUnsupportedError(errorBody))
                {
                    return OllamaChatResult.UnsupportedTools();
                }

                response.EnsureSuccessStatusCode();
            }

            OllamaChatResponse? chatResponse =
                await response.Content.ReadFromJsonAsync<OllamaChatResponse>(
                    cancellationToken: cancellationToken);

            OllamaChatMessage? message = chatResponse?.Message;
            if (message is null)
            {
                throw new InvalidOperationException("Ollama returned an empty response.");
            }

            var toolCalls = new List<OllamaToolCall>();
            if (message.ToolCalls is { Count: > 0 })
            {
                foreach (OllamaResponseToolCall call in message.ToolCalls)
                {
                    string? name = call.Function?.Name;
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        continue;
                    }

                    Dictionary<string, JsonElement> arguments =
                        call.Function?.Arguments ?? new Dictionary<string, JsonElement>();

                    toolCalls.Add(new OllamaToolCall(name, arguments));
                }
            }

            return new OllamaChatResult(message.Content, toolCalls);
        }

        private static bool IsToolsUnsupportedError(string errorBody)
        {
            return errorBody.Contains("does not support tools", StringComparison.OrdinalIgnoreCase);
        }

        private static OllamaRequestMessage ToRequestMessage(OllamaChatTurn turn)
        {
            List<OllamaRequestToolCall>? toolCalls = null;
            if (turn.ToolCalls is { Count: > 0 })
            {
                toolCalls = turn.ToolCalls
                    .Select(call => new OllamaRequestToolCall
                    {
                        Type = "function",
                        Function = new OllamaRequestToolCallFunction
                        {
                            Name = call.Name,
                            Arguments = call.Arguments.ToDictionary(
                                pair => pair.Key,
                                pair => (object)pair.Value)
                        }
                    })
                    .ToList();
            }

            return new OllamaRequestMessage
            {
                Role = turn.Role,
                Content = turn.Content,
                ToolCalls = toolCalls,
                ToolName = turn.ToolName
            };
        }

        private static OllamaRequestTool ToRequestTool(OllamaToolDefinition tool)
        {
            return new OllamaRequestTool
            {
                Type = "function",
                Function = new OllamaRequestToolFunction
                {
                    Name = tool.Name,
                    Description = tool.Description,
                    Parameters = new OllamaRequestToolParameters
                    {
                        Type = "object",
                        Properties = tool.Properties.ToDictionary(
                            pair => pair.Key,
                            pair => new OllamaRequestToolProperty
                            {
                                Type = pair.Value.Type,
                                Description = pair.Value.Description
                            }),
                        Required = tool.Required.ToList()
                    }
                }
            };
        }

        private sealed class OllamaChatRequest
        {
            [JsonPropertyName("model")]
            public string Model { get; set; } = "";

            [JsonPropertyName("messages")]
            public List<OllamaRequestMessage> Messages { get; set; } = new();

            [JsonPropertyName("stream")]
            public bool Stream { get; set; }

            [JsonPropertyName("tools")]
            public List<OllamaRequestTool>? Tools { get; set; }
        }

        private sealed class OllamaRequestMessage
        {
            [JsonPropertyName("role")]
            public string Role { get; set; } = "";

            [JsonPropertyName("content")]
            public string Content { get; set; } = "";

            [JsonPropertyName("tool_calls")]
            public List<OllamaRequestToolCall>? ToolCalls { get; set; }

            [JsonPropertyName("tool_name")]
            public string? ToolName { get; set; }
        }

        private sealed class OllamaRequestToolCall
        {
            [JsonPropertyName("type")]
            public string Type { get; set; } = "function";

            [JsonPropertyName("function")]
            public OllamaRequestToolCallFunction? Function { get; set; }
        }

        private sealed class OllamaRequestToolCallFunction
        {
            [JsonPropertyName("name")]
            public string Name { get; set; } = "";

            [JsonPropertyName("arguments")]
            public Dictionary<string, object> Arguments { get; set; } = new();
        }

        private sealed class OllamaRequestTool
        {
            [JsonPropertyName("type")]
            public string Type { get; set; } = "function";

            [JsonPropertyName("function")]
            public OllamaRequestToolFunction? Function { get; set; }
        }

        private sealed class OllamaRequestToolFunction
        {
            [JsonPropertyName("name")]
            public string Name { get; set; } = "";

            [JsonPropertyName("description")]
            public string Description { get; set; } = "";

            [JsonPropertyName("parameters")]
            public OllamaRequestToolParameters? Parameters { get; set; }
        }

        private sealed class OllamaRequestToolParameters
        {
            [JsonPropertyName("type")]
            public string Type { get; set; } = "object";

            [JsonPropertyName("properties")]
            public Dictionary<string, OllamaRequestToolProperty> Properties { get; set; } = new();

            [JsonPropertyName("required")]
            public List<string> Required { get; set; } = new();
        }

        private sealed class OllamaRequestToolProperty
        {
            [JsonPropertyName("type")]
            public string Type { get; set; } = "";

            [JsonPropertyName("description")]
            public string Description { get; set; } = "";
        }

        private sealed class OllamaChatResponse
        {
            [JsonPropertyName("message")]
            public OllamaChatMessage? Message { get; set; }
        }

        private sealed class OllamaChatMessage
        {
            [JsonPropertyName("role")]
            public string Role { get; set; } = "";

            [JsonPropertyName("content")]
            public string? Content { get; set; }

            [JsonPropertyName("tool_calls")]
            public List<OllamaResponseToolCall>? ToolCalls { get; set; }
        }

        private sealed class OllamaResponseToolCall
        {
            [JsonPropertyName("function")]
            public OllamaResponseToolCallFunction? Function { get; set; }
        }

        private sealed class OllamaResponseToolCallFunction
        {
            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("arguments")]
            public Dictionary<string, JsonElement>? Arguments { get; set; }
        }
    }

    public sealed class OllamaChatTurn
    {
        public OllamaChatTurn(
            string role,
            string content,
            IReadOnlyList<OllamaToolCall>? toolCalls = null,
            string? toolName = null)
        {
            Role = role;
            Content = content ?? string.Empty;
            ToolCalls = toolCalls;
            ToolName = toolName;
        }

        public string Role { get; }

        public string Content { get; }

        public IReadOnlyList<OllamaToolCall>? ToolCalls { get; }

        public string? ToolName { get; }
    }

    public sealed class OllamaToolCall
    {
        public OllamaToolCall(string name, IReadOnlyDictionary<string, JsonElement> arguments)
        {
            Name = name;
            Arguments = arguments;
        }

        public OllamaToolCall(string name, IReadOnlyDictionary<string, string> arguments)
        {
            Name = name;
            Arguments = arguments.ToDictionary(
                pair => pair.Key,
                pair => JsonSerializer.SerializeToElement(pair.Value),
                StringComparer.Ordinal);
        }

        public string Name { get; }

        public IReadOnlyDictionary<string, JsonElement> Arguments { get; }
    }

    public sealed class OllamaToolDefinition
    {
        public OllamaToolDefinition(
            string name,
            string description,
            IReadOnlyDictionary<string, OllamaToolParameter> properties,
            IReadOnlyList<string> required)
        {
            Name = name;
            Description = description;
            Properties = properties;
            Required = required;
        }

        public string Name { get; }

        public string Description { get; }

        public IReadOnlyDictionary<string, OllamaToolParameter> Properties { get; }

        public IReadOnlyList<string> Required { get; }
    }

    public sealed class OllamaToolParameter
    {
        public OllamaToolParameter(string type, string description)
        {
            Type = type;
            Description = description;
        }

        public string Type { get; }

        public string Description { get; }
    }

    public sealed class OllamaChatResult
    {
        private OllamaChatResult(
            string? content,
            IReadOnlyList<OllamaToolCall> toolCalls,
            bool toolsUnsupported)
        {
            Content = content;
            ToolCalls = toolCalls;
            ToolsUnsupported = toolsUnsupported;
        }

        public OllamaChatResult(string? content, IReadOnlyList<OllamaToolCall> toolCalls)
            : this(content, toolCalls, toolsUnsupported: false)
        {
        }

        public string? Content { get; }

        public IReadOnlyList<OllamaToolCall> ToolCalls { get; }

        public bool ToolsUnsupported { get; }

        public static OllamaChatResult UnsupportedTools()
        {
            return new OllamaChatResult(
                content: null,
                toolCalls: Array.Empty<OllamaToolCall>(),
                toolsUnsupported: true);
        }
    }
}
