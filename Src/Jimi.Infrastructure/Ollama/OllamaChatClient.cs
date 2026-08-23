using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Jimi.Infrastructure.Ollama
{
    public sealed class OllamaChatClient : IDisposable
    {
        private const string ChatUrl = "http://localhost:11434/api/chat";
        private const string ModelName = "gemma2:9b";

        private readonly HttpClient _httpClient;

        public OllamaChatClient()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(5)
            };
        }

        public async Task<string> ChatAsync(
            IReadOnlyList<OllamaChatTurn> messages,
            CancellationToken cancellationToken = default)
        {
            var request = new OllamaChatRequest
            {
                Model = ModelName,
                Stream = false,
                Messages = messages
                    .Select(message => new OllamaChatMessage
                    {
                        Role = message.Role,
                        Content = message.Content
                    })
                    .ToList()
            };

            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(ChatUrl, request, cancellationToken);
            response.EnsureSuccessStatusCode();

            OllamaChatResponse? chatResponse = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(cancellationToken: cancellationToken);

            string? content = chatResponse?.Message?.Content;
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new InvalidOperationException("Ollama returned an empty response.");
            }

            return content;
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }

        private sealed class OllamaChatRequest
        {
            [JsonPropertyName("model")]
            public string Model { get; set; } = "";

            [JsonPropertyName("messages")]
            public List<OllamaChatMessage> Messages { get; set; } = new();

            [JsonPropertyName("stream")]
            public bool Stream { get; set; }
        }

        private sealed class OllamaChatMessage
        {
            [JsonPropertyName("role")]
            public string Role { get; set; } = "";

            [JsonPropertyName("content")]
            public string Content { get; set; } = "";
        }

        private sealed class OllamaChatResponse
        {
            [JsonPropertyName("message")]
            public OllamaChatMessage? Message { get; set; }
        }
    }

    public sealed class OllamaChatTurn
    {
        public OllamaChatTurn(string role, string content)
        {
            Role = role;
            Content = content;
        }

        public string Role { get; }

        public string Content { get; }
    }
}
