using Azure.AI.OpenAI;
using OpenAI.Chat;
using OpenAI.Responses;
using System.ClientModel;

#pragma warning disable OPENAI001


// OpenAI.Responses ResponsesClient is used here to perform LLM calls.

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

        var responsesClient = new ResponsesClient(
            new ApiKeyCredential(apiKey),
            new ResponsesClientOptions
            {
                Endpoint = new Uri($"{baseUrl.TrimEnd('/')}/openai/v1/")
            });

        await SimpleResponsesCall(responsesClient, model);
    }

    private static async Task SimpleResponsesCall(ResponsesClient responsesClient, string model)
    {
        Console.WriteLine("SimpleResponsesCall");

        ResponseResult response = await responsesClient.CreateResponseAsync(
            model,
            "You are a helpful assistant. Keep answers short. Say hello in three languages.");

        Console.WriteLine(response.GetOutputText());
        Console.WriteLine();
    }
}
