using Jimi.Core.Tools;

namespace Jimi.Core.Agent
{
    public sealed class ToolRegistry
    {
        private readonly Dictionary<string, ITool> _tools =
            new(StringComparer.OrdinalIgnoreCase);

        public void Register(ITool tool)
        {
            ArgumentNullException.ThrowIfNull(tool);
            ArgumentException.ThrowIfNullOrWhiteSpace(tool.Name);

            if (!_tools.TryAdd(tool.Name, tool))
            {
                throw new InvalidOperationException(
                    $"A tool named '{tool.Name}' is already registered.");
            }
        }

        public bool TryGet(string name, out ITool? tool)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            return _tools.TryGetValue(name, out tool);
        }

        public ITool? Get(string name)
        {
            return TryGet(name, out ITool? tool) ? tool : null;
        }

        public IReadOnlyList<ITool> GetAll()
        {
            return _tools.Values.ToArray();
        }
    }
}
