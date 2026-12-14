using Microsoft.Extensions.Configuration;

namespace Jimi.Core.Configuration
{
    internal enum JimiProvider
    {
        Ollama,
        OpenAi
    }

    internal sealed class JimiConfiguration
    {
        private JimiConfiguration(
            JimiProvider provider,
            string ollamaBaseUrl,
            string ollamaModel,
            string? openAiApiKey,
            string openAiBaseUrl,
            string openAiModel)
        {
            Provider = provider;
            OllamaBaseUrl = ollamaBaseUrl;
            OllamaModel = ollamaModel;
            OpenAiApiKey = openAiApiKey;
            OpenAiBaseUrl = openAiBaseUrl;
            OpenAiModel = openAiModel;
        }

        public JimiProvider Provider { get; }
        public string OllamaBaseUrl { get; }
        public string OllamaModel { get; }
        public string? OpenAiApiKey { get; }
        public string OpenAiBaseUrl { get; }
        public string OpenAiModel { get; }

        public static JimiConfiguration Load()
        {
            DotEnvLoader.Load();

            IConfiguration configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                .AddEnvironmentVariables()
                .Build();

            string provider = ReadRequired(configuration, "JIMI_LLM_PROVIDER");
            return provider.ToLowerInvariant() switch
            {
                "ollama" => CreateOllamaConfiguration(configuration),
                "openai" => CreateOpenAiConfiguration(configuration),
                _ => throw new InvalidOperationException(
                    $"Unsupported JIMI_LLM_PROVIDER '{provider}'. Choose 'ollama' or 'openai'.")
            };
        }

        private static JimiConfiguration CreateOllamaConfiguration(IConfiguration configuration)
        {
            string baseUrl = ReadRequired(configuration, "JIMI_OLLAMA_BASE_URL");
            string model = ReadRequired(configuration, "JIMI_OLLAMA_MODEL");

            ValidateBaseUrl("JIMI_OLLAMA_BASE_URL", baseUrl);
            ValidateModel("JIMI_OLLAMA_MODEL", model);

            return new JimiConfiguration(
                JimiProvider.Ollama,
                NormalizeBaseUrl(baseUrl),
                model,
                openAiApiKey: null,
                openAiBaseUrl: string.Empty,
                openAiModel: string.Empty);
        }

        private static JimiConfiguration CreateOpenAiConfiguration(IConfiguration configuration)
        {
            string? apiKey = configuration["JIMI_OPENAI_API_KEY"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                apiKey = configuration["OPENAI_API_KEY"];
            }

            if (string.IsNullOrWhiteSpace(apiKey) || IsPlaceholderApiKey(apiKey))
            {
                throw new InvalidOperationException(
                    "OpenAI is selected but no API key is configured. Set JIMI_OPENAI_API_KEY in .env or the process environment.");
            }

            string baseUrl = ReadRequired(configuration, "JIMI_OPENAI_BASE_URL");
            string model = ReadRequired(configuration, "JIMI_OPENAI_MODEL");

            ValidateBaseUrl("JIMI_OPENAI_BASE_URL", baseUrl);
            ValidateModel("JIMI_OPENAI_MODEL", model);

            return new JimiConfiguration(
                JimiProvider.OpenAi,
                ollamaBaseUrl: string.Empty,
                ollamaModel: string.Empty,
                apiKey.Trim(),
                NormalizeBaseUrl(baseUrl),
                model);
        }

        private static string ReadRequired(IConfiguration configuration, string key)
        {
            string? value = configuration[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException(
                    $"Required setting '{key}' is missing or empty in appsettings.json and the environment.");
            }

            return value.Trim();
        }

        private static void ValidateBaseUrl(string name, string value)
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) ||
                (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
                string.IsNullOrEmpty(uri.Host) ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                !string.IsNullOrEmpty(uri.Query) ||
                !string.IsNullOrEmpty(uri.Fragment))
            {
                throw new InvalidOperationException(
                    $"{name} must be an absolute HTTP or HTTPS base URL without credentials, query, or fragment.");
            }
        }

        private static string NormalizeBaseUrl(string value)
        {
            return value.TrimEnd('/') + "/";
        }

        private static void ValidateModel(string name, string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Contains(' '))
            {
                throw new InvalidOperationException($"{name} must contain a model name without spaces.");
            }
        }

        private static bool IsPlaceholderApiKey(string value)
        {
            string normalized = value.Trim();
            return normalized.Equals("your-api-key", StringComparison.OrdinalIgnoreCase) ||
                normalized.Equals("replace_with_your_api_key", StringComparison.OrdinalIgnoreCase) ||
                (normalized.StartsWith("<", StringComparison.Ordinal) && normalized.EndsWith(">", StringComparison.Ordinal));
        }
    }
}
