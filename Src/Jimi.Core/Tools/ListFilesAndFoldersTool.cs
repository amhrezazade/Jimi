using Jimi.Core.Agent;

namespace Jimi.Core.Tools
{
    public sealed class ListFilesAndFoldersTool : ITool
    {
        public string Name => "list_files_and_folders";

        public string Description =>
            "Lists a folder's files and subfolders recursively as a readable tree. " +
            "Skips folders that cannot be accessed and continues with accessible folders. " +
            "Provide the folder path, such as C:/ on Windows.";

        public IReadOnlyList<ToolParameter> Parameters { get; } =
        [
            new ToolParameter(
                name: "folder_path",
                type: "string",
                description: "The path of the folder to list.",
                required: true)
        ];

        public async Task<ToolResult> ExecuteAsync(
            ToolCall toolCall,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(toolCall);

            if (!string.Equals(toolCall.Name, Name, StringComparison.OrdinalIgnoreCase))
            {
                return ToolResult.Failure(
                    $"ListFilesAndFoldersTool cannot execute tool '{toolCall.Name}'.");
            }

            if (!toolCall.Arguments.TryGetValue("folder_path", out string? folderPath) ||
                string.IsNullOrWhiteSpace(folderPath))
            {
                return ToolResult.Failure("Missing required argument 'folder_path'.");
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(folderPath);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return ToolResult.Failure($"The folder path '{folderPath}' is invalid: {ex.Message}");
            }

            if (!Directory.Exists(fullPath))
            {
                return ToolResult.Failure($"The folder '{folderPath}' does not exist or cannot be accessed.");
            }

            try
            {
                string tree = await Task.Run(
                    () => BuildTree(fullPath, cancellationToken),
                    cancellationToken);
                return ToolResult.Success(tree);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (DirectoryNotAccessibleException)
            {
                return ToolResult.Failure($"Could not access folder '{folderPath}'.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
                                       ArgumentException or NotSupportedException)
            {
                return ToolResult.Failure($"Could not list folder '{folderPath}': {ex.Message}");
            }
        }

        private static string BuildTree(string folderPath, CancellationToken cancellationToken)
        {
            var root = new DirectoryInfo(folderPath);
            string rootName = string.IsNullOrEmpty(root.Name)
                ? (Path.GetPathRoot(folderPath) ?? folderPath)
                : root.Name + "/";

            if (!TryBuildEntries(folderPath, cancellationToken, out IReadOnlyList<TreeEntry> entries))
            {
                throw new DirectoryNotAccessibleException();
            }

            var lines = new List<string> { NormalizeSeparators(rootName) };
            AppendEntries(entries, string.Empty, lines, cancellationToken);
            return string.Join(Environment.NewLine, lines);
        }

        private static bool TryBuildEntries(
            string folderPath,
            CancellationToken cancellationToken,
            out IReadOnlyList<TreeEntry> entries)
        {
            var foundEntries = new List<TreeEntry>();
            IEnumerator<string> enumerator;

            try
            {
                enumerator = Directory.EnumerateFileSystemEntries(folderPath).GetEnumerator();
            }
            catch (Exception ex) when (IsIgnorableFileSystemError(ex))
            {
                entries = Array.Empty<TreeEntry>();
                return false;
            }

            using (enumerator)
            {
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    string entryPath;
                    try
                    {
                        if (!enumerator.MoveNext())
                        {
                            break;
                        }

                        entryPath = enumerator.Current;
                    }
                    catch (Exception ex) when (IsIgnorableFileSystemError(ex))
                    {
                        if (foundEntries.Count == 0)
                        {
                            entries = Array.Empty<TreeEntry>();
                            return false;
                        }

                        break;
                    }

                    FileAttributes attributes;
                    try
                    {
                        attributes = File.GetAttributes(entryPath);
                    }
                    catch (Exception ex) when (IsIgnorableFileSystemError(ex))
                    {
                        continue;
                    }

                    bool isDirectory = (attributes & FileAttributes.Directory) != 0;
                    bool isLink = (attributes & FileAttributes.ReparsePoint) != 0;
                    string name = Path.GetFileName(entryPath.TrimEnd(
                        Path.DirectorySeparatorChar,
                        Path.AltDirectorySeparatorChar));
                    IReadOnlyList<TreeEntry> children = Array.Empty<TreeEntry>();

                    if (isDirectory && !isLink &&
                        !TryBuildEntries(entryPath, cancellationToken, out children))
                    {
                        continue;
                    }

                    foundEntries.Add(new TreeEntry(name, isDirectory, children));
                }
            }

            entries = foundEntries
                .OrderBy(entry => entry.IsDirectory ? 0 : 1)
                .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(entry => entry.Name, StringComparer.Ordinal)
                .ToArray();
            return true;
        }

        private static void AppendEntries(
            IReadOnlyList<TreeEntry> entries,
            string indentation,
            ICollection<string> lines,
            CancellationToken cancellationToken)
        {
            for (int index = 0; index < entries.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                TreeEntry entry = entries[index];
                bool isLast = index == entries.Count - 1;
                string branch = isLast ? "└── " : "├── ";
                string entryName = entry.IsDirectory ? entry.Name + "/" : entry.Name;
                lines.Add(indentation + branch + entryName);

                if (entry.Children.Count > 0)
                {
                    string childIndentation = indentation + (isLast ? "    " : "│   ");
                    AppendEntries(entry.Children, childIndentation, lines, cancellationToken);
                }
            }
        }

        private static bool IsIgnorableFileSystemError(Exception exception)
        {
            return exception is IOException or UnauthorizedAccessException or
                System.Security.SecurityException;
        }

        private static string NormalizeSeparators(string path)
        {
            return path.Replace(Path.DirectorySeparatorChar, '/').Replace(Path.AltDirectorySeparatorChar, '/');
        }

        private sealed record TreeEntry(
            string Name,
            bool IsDirectory,
            IReadOnlyList<TreeEntry> Children);

        private sealed class DirectoryNotAccessibleException : IOException
        {
        }
    }
}
