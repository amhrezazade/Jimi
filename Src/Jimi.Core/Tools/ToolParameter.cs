namespace Jimi.Core.Tools
{
    public sealed class ToolParameter
    {
        public ToolParameter(string name, string type, string description, bool required = true)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentException.ThrowIfNullOrWhiteSpace(type);
            ArgumentException.ThrowIfNullOrWhiteSpace(description);

            Name = name;
            Type = type;
            Description = description;
            Required = required;
        }

        public string Name { get; }

        public string Type { get; }

        public string Description { get; }

        public bool Required { get; }
    }
}
