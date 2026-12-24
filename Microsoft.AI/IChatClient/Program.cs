using Azure.AI.OpenAI;
using Microsoft.Extensions.AI;
using OpenAI.Chat;
using System.ClientModel;
using System.ComponentModel;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;


// Microsoft.Extensions.AI IChatClient is used here to perform LLM calls.

internal class Program
{
    private static async Task Main()
    {
        DotNetEnv.Env.Load();

        string apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
            ?? throw new ArgumentException("OPENAI_API_KEY is not set in .env");
        string baseUrl = Environment.GetEnvironmentVariable("OPENAI_BASE_URL")
            ?? throw new ArgumentException("OPENAI_BASE_URL is not set in .env");
        string model = Environment.GetEnvironmentVariable("OPENAI_MODEL")
            ?? throw new ArgumentException("OPENAI_MODEL is not set in .env");

        // Connect via OpenAIClient:
        // var client = new OpenAIClient(
        //    new ApiKeyCredential(apiKey),
        //    new OpenAIClientOptions { Endpoint = new Uri(baseUrl) });

        var client = new AzureOpenAIClient(
            new Uri(baseUrl),
            new ApiKeyCredential(apiKey));

        var chatClient = client.GetChatClient(model);

        await SimpleLlmCall(chatClient);
        //await LlmCallWithTool(chatClient);
        //await LlmCallWithSession(chatClient);
    }

    private static async Task SimpleLlmCall(ChatClient chatClient)
    {
        Console.WriteLine("SimpleLlmCall");

        var client = chatClient.AsIChatClient();

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a helpful assistant. Keep answers short."),
            new(ChatRole.User, "Say hello in three languages")
        };

        var result = await client.GetResponseAsync(messages);

        Console.WriteLine(result);
        Console.WriteLine();
    }

    private static async Task LlmCallWithTool(ChatClient chatClient)
    {
        Console.WriteLine("LlmCallWithTool");

        IChatClient client = chatClient
            .AsIChatClient()
            .AsBuilder()
            .UseFunctionInvocation()
            .Build();

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a helpful assistant. Keep answers short."),
            new(ChatRole.User, "What is the weather like in Amsterdam?")
        };
        var options = new ChatOptions
        {
            Tools = [AIFunctionFactory.Create(GetWeather)]
        };

        ChatResponse response = await client.GetResponseAsync(messages, options);
        Console.WriteLine(response.Text);
        Console.WriteLine();
    }

    [Description("Get the weather for a given location.")]
    static string GetWeather([Description("The location to get the weather for.")] string location)
        => $"The weather in {location} is cloudy with a high of 15°C.";


    private static async Task LlmCallWithSession(ChatClient chatClient)
    {
        Console.WriteLine("LlmCallWithSession");

        IChatClient client = chatClient.AsIChatClient();
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a friendly assistant. Keep your answers brief.")
        };

        // First turn
        messages.Add(new ChatMessage(ChatRole.User, "My name is Alice and I love hiking."));
        ChatResponse firstResponse = await client.GetResponseAsync(messages);
        messages.AddRange(firstResponse.Messages);
        Console.WriteLine(firstResponse.Text);

        // Second turn - the agent remembers the user's name and hobby
        messages.Add(new ChatMessage(ChatRole.User, "What do you remember about me?"));
        ChatResponse secondResponse = await client.GetResponseAsync(messages);
        messages.AddRange(secondResponse.Messages);
        Console.WriteLine(secondResponse.Text);
        Console.WriteLine();
    }
}
