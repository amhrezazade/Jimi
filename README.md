# Jimi

Jimi supports local Ollama and OpenAI-compatible chat completion services. Ollama remains the default provider.

## Select a provider

Jimi uses `Microsoft.Extensions.Configuration` to combine `appsettings.json` with process environment variables. `appsettings.json` is copied beside both app executables; process environment variables override matching JSON values. Configuration is loaded and validated while `JimiComposition.CreateAgent()` creates the client, so invalid providers, URLs, model names, or a missing OpenAI key fail there with an actionable message.

The optional `.env` file is loaded into environment variables before `IConfiguration` is built. It is read beside the application executable or at the root containing `Jimi.sln`; it will not search through unrelated parent directories or the current working directory. Existing process environment variables take precedence. Set `JIMI_ENV_FILE` to use a specific file path. The built-in configuration providers do not read `.env` files directly.

Edit `appsettings.json` for non-secret defaults. For local secrets, edit the ignored `.env` file or copy `.env.example` to `.env`. The same values can be supplied as process environment variables:

| Variable | Description |
| --- | --- |
| `JIMI_LLM_PROVIDER` | `ollama` (default) or `openai` |
| `JIMI_OLLAMA_BASE_URL` | Ollama server base URL. Defaults to `http://localhost:11434`. |
| `JIMI_OLLAMA_MODEL` | Ollama model name. Defaults to `lfm2.5:8b`. |
| `JIMI_OPENAI_API_KEY` | API key for OpenAI or the configured compatible service. `OPENAI_API_KEY` is also accepted. |
| `JIMI_OPENAI_MODEL` | Model name. Defaults to `gpt-4o-mini`. |
| `JIMI_OPENAI_BASE_URL` | API base URL ending at the version root, such as `https://api.openai.com/v1/`. Defaults to the OpenAI API. |

The OpenAI provider uses the Chat Completions API and supports function tool calls. For another compatible service, set its base URL and model; that service must support the same chat and function calling format.

## Available tools

Jimi can list a folder's contents recursively as a tree. For example, ask it to list `C:/`; the tool accepts a `folder_path` and returns folders and files in a readable tree format. Directory links are shown but not traversed, and folders it cannot access are skipped.

Jimi can also read a text file and return its full contents. For example, ask it to read `C:/file.txt`; the tool accepts a `file_path` and returns the text unchanged.

### PowerShell example

```powershell
$env:JIMI_LLM_PROVIDER = "openai"
$env:JIMI_OPENAI_API_KEY = "your-api-key"
$env:JIMI_OPENAI_MODEL = "gpt-4o-mini"
dotnet run --project .\Src\Jimi.Cli
```

Or edit the `.env` entries and then run:

```powershell
dotnet run --project .\Src\Jimi.Cli
```

To use Ollama again, set `JIMI_LLM_PROVIDER` to `ollama` or remove it. No API key is required for Ollama.
