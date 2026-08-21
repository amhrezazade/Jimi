using Jimi.Core.Chat;
using Jimi.Infrastructure.Ollama;

Console.WriteLine("Jimi CLI");
Console.WriteLine("Type a message and press Enter.");
Console.WriteLine("Type /exit to quit.");
Console.WriteLine();

using OllamaChatClient chatClient = new();

while (true)
{
    Console.Write("You: ");
    string? input = Console.ReadLine();
    if (input is null)
    {
        break;
    }

    string prompt = input.Trim();
    if (prompt.Length == 0)
    {
        continue;
    }

    if (string.Equals(prompt, "/exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    try
    {
        ChatMessage reply = await chatClient.ChatAsync(
            [new ChatMessage("user", prompt)]);
        Console.WriteLine("Jimi: " + reply.Content);
        Console.WriteLine();
    }
    catch (Exception)
    {
        Console.WriteLine("Jimi: Unable to connect to Ollama. Make sure Ollama is running.");
        Console.WriteLine();
    }
}
