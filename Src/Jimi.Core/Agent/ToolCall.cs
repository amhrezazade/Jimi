namespace Jimi.Core.Agent
{
    public sealed class ToolCall
    {
        public ToolCall(string name, IReadOnlyDictionary<string, string> arguments)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            Name = name;
            Arguments = arguments ?? new Dictionary<string, string>();
        }

        public string Name { get; }

        public IReadOnlyDictionary<string, string> Arguments { get; }
    }
}
