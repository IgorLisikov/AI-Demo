using Azure.AI.OpenAI;
using OpenAI.Chat;
using System.ClientModel;


// OpenAI.Chat ChatClient is used here to perform LLM calls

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

        // var client = new OpenAIClient(  // non-azure
        //    new ApiKeyCredential(apiKey),
        //    new OpenAIClientOptions { Endpoint = new Uri(baseUrl) });

        var client = new AzureOpenAIClient(
            new Uri(baseUrl),
            new ApiKeyCredential(apiKey));

        ChatClient chatClient = client.GetChatClient(model);

        await SimpleChatCompletionsCall(chatClient);
    }

    private static async Task SimpleChatCompletionsCall(ChatClient chatClient)
    {
        Console.WriteLine("SimpleChatCompletionsCall");

        ChatMessage[] messages =
        [
            new SystemChatMessage("You are a helpful assistant. Keep answers short."),
            new UserChatMessage("Say hello in three languages")
        ];

        ChatCompletion completion = await chatClient.CompleteChatAsync(messages);
        Console.WriteLine(completion.Content[0].Text);
        Console.WriteLine();
    }
}
