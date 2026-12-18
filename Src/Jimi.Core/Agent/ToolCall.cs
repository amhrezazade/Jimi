namespace Jimi.Core.Agent
{
    public sealed class ToolCall
    {
        public ToolCall(
            string name,
            IReadOnlyDictionary<string, string> arguments,
            string? id = null,
            string? rawArgumentsJson = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            Name = name;
            Arguments = arguments ?? new Dictionary<string, string>();
            Id = string.IsNullOrWhiteSpace(id) ? $"call_{Guid.NewGuid():N}" : id;
            RawArgumentsJson = rawArgumentsJson;
        }

        public string Name { get; }

        public IReadOnlyDictionary<string, string> Arguments { get; }

        public string Id { get; }

        public string? RawArgumentsJson { get; }
    }
}
