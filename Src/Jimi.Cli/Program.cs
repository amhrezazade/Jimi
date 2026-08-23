using Jimi.Core.Chat;

Console.WriteLine("Jimi CLI");
Console.WriteLine("Type a message and press Enter.");
Console.WriteLine("Type /clear to reset the conversation.");
Console.WriteLine("Type /exit to quit.");
Console.WriteLine();

using JimiChatService chatService = new(new ChatClient());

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

    if (string.Equals(prompt, "/clear", StringComparison.OrdinalIgnoreCase))
    {
        chatService.ClearConversation();
        Console.WriteLine("Conversation cleared.");
        Console.WriteLine();
        continue;
    }

    try
    {
        string reply = await chatService.SendMessageAsync(prompt);
        Console.WriteLine("Jimi: " + reply);
        Console.WriteLine();
    }
    catch (Exception)
    {
        Console.WriteLine("Jimi: Unable to connect to Ollama. Make sure Ollama is running.");
        Console.WriteLine();
    }
}
