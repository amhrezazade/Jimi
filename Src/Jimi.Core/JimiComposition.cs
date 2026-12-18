using Jimi.Core.Agent;
using Jimi.Core.Chat;
using Jimi.Core.Configuration;
using Jimi.Core.Tools;
using Jimi.Infrastructure.OpenAI;

namespace Jimi.Core
{
    public static class JimiComposition
    {
        public static JimiAgent CreateAgent(
            int maximumToolIterations = JimiAgent.DefaultMaximumToolIterations)
        {
            JimiConfiguration configuration = JimiConfiguration.Load();
            IChatClient chatClient = CreateChatClient(configuration);

            var toolRegistry = new ToolRegistry();
            toolRegistry.Register(new ListFilesAndFoldersTool());
            toolRegistry.Register(new ReadTextFileTool());

            return new JimiAgent(chatClient, toolRegistry, maximumToolIterations);
        }

        private static IChatClient CreateChatClient(JimiConfiguration configuration)
        {
            return configuration.Provider switch
            {
                JimiProvider.Ollama => new ChatClient(
                    configuration.OllamaBaseUrl,
                    configuration.OllamaModel),
                JimiProvider.OpenAi => new OpenAiChatAdapter(new OpenAiChatClient(
                    configuration.OpenAiApiKey!,
                    configuration.OpenAiModel,
                    configuration.OpenAiBaseUrl)),
                _ => throw new InvalidOperationException("The selected AI provider is not supported.")
            };
        }
    }
}
