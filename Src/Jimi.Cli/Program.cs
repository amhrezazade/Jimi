using Jimi.Core;
using Jimi.Core.Agent;

Console.WriteLine("Jimi CLI");
Console.WriteLine("Type a message and press Enter.");
Console.WriteLine("Type /clear to reset the conversation.");
Console.WriteLine("Type /exit to quit.");
Console.WriteLine();

using JimiAgent agent = JimiComposition.CreateAgent();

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
        agent.ClearConversation();
        Console.WriteLine("Conversation cleared.");
        Console.WriteLine();
        continue;
    }

    try
    {
        string reply = await agent.RunAsync(prompt);
        Console.WriteLine("Jimi: " + reply);
        Console.WriteLine();
    }
    catch (Exception)
    {
        Console.WriteLine("Jimi: Unable to reach the configured AI service. Check the provider settings and connection.");
        Console.WriteLine();
    }
}
