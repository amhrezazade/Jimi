using Jimi.Core.Agent;
using Jimi.Core.Chat;
using Jimi.Core.Tools;

namespace Jimi.Core
{
    public static class JimiComposition
    {
        public static JimiAgent CreateAgent(
            int maximumToolIterations = JimiAgent.DefaultMaximumToolIterations)
        {
            var toolRegistry = new ToolRegistry();
            toolRegistry.Register(new EchoTool());

            return new JimiAgent(
                new ChatClient(),
                toolRegistry,
                maximumToolIterations);
        }
    }
}
