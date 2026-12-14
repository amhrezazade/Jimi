namespace Jimi.Core.Configuration
{
    internal static class DotEnvLoader
    {
        public static void Load()
        {
            string? configuredPath = Environment.GetEnvironmentVariable("JIMI_ENV_FILE");
            if (!string.IsNullOrWhiteSpace(configuredPath))
            {
                string path = Path.GetFullPath(configuredPath, Environment.CurrentDirectory);
                if (!File.Exists(path))
                {
                    throw new InvalidOperationException($"The configured environment file was not found: {path}");
                }

                LoadFile(path);
                return;
            }

            string localPath = Path.Combine(AppContext.BaseDirectory, ".env");
            if (File.Exists(localPath))
            {
                LoadFile(localPath);
                return;
            }

            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "Jimi.sln")))
                {
                    string path = Path.Combine(directory.FullName, ".env");
                    if (File.Exists(path))
                    {
                        LoadFile(path);
                    }

                    return;
                }

                directory = directory.Parent;
            }
        }

        private static void LoadFile(string path)
        {
            int lineNumber = 0;
            foreach (string rawLine in File.ReadLines(path))
            {
                lineNumber++;
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                {
                    continue;
                }

                if (line.StartsWith("export ", StringComparison.Ordinal))
                {
                    line = line[7..].TrimStart();
                }

                int separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0)
                {
                    throw new InvalidOperationException(
                        $"Invalid environment setting in {path} at line {lineNumber}. Expected KEY=value.");
                }

                string key = line[..separatorIndex].Trim();
                if (!IsValidKey(key))
                {
                    throw new InvalidOperationException(
                        $"Invalid environment variable name in {path} at line {lineNumber}.");
                }

                string value = ParseValue(line[(separatorIndex + 1)..].Trim());
                if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
                {
                    Environment.SetEnvironmentVariable(key, value);
                }
            }
        }

        private static string ParseValue(string value)
        {
            if (value.Length > 0 && (value[0] == '"' || value[0] == '\''))
            {
                char quote = value[0];
                int closingQuote = FindClosingQuote(value, quote);
                if (closingQuote < 0)
                {
                    throw new InvalidOperationException("An environment setting contains an unmatched quote.");
                }

                string trailingText = value[(closingQuote + 1)..].Trim();
                if (trailingText.Length > 0 && !trailingText.StartsWith('#'))
                {
                    throw new InvalidOperationException("Unexpected text follows a quoted environment value.");
                }

                string quotedValue = value[1..closingQuote];
                return quote == '"' ? UnescapeDoubleQuotedValue(quotedValue) : quotedValue;
            }

            int commentIndex = value.IndexOf(" #", StringComparison.Ordinal);
            return (commentIndex >= 0 ? value[..commentIndex] : value).TrimEnd();
        }

        private static int FindClosingQuote(string value, char quote)
        {
            bool escaped = false;
            for (int index = 1; index < value.Length; index++)
            {
                if (quote == '"' && value[index] == '\\' && !escaped)
                {
                    escaped = true;
                    continue;
                }

                if (value[index] == quote && !escaped)
                {
                    return index;
                }

                escaped = false;
            }

            return -1;
        }

        private static string UnescapeDoubleQuotedValue(string value)
        {
            var result = new System.Text.StringBuilder(value.Length);
            for (int index = 0; index < value.Length; index++)
            {
                char current = value[index];
                if (current != '\\' || index + 1 >= value.Length)
                {
                    result.Append(current);
                    continue;
                }

                char next = value[++index];
                result.Append(next switch
                {
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    '"' => '"',
                    '\\' => '\\',
                    _ => next
                });
            }

            return result.ToString();
        }

        private static bool IsValidKey(string key)
        {
            if (key.Length == 0 || !(char.IsAsciiLetter(key[0]) || key[0] == '_'))
            {
                return false;
            }

            return key.Skip(1).All(character => char.IsAsciiLetterOrDigit(character) || character == '_');
        }
    }
}
