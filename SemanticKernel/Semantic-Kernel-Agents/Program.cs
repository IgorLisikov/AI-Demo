using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using System.ComponentModel;


// Microsoft.SemanticKernel.Agents ChatCompletionAgent is used here to perform agentic LLM calls.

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


        var builder = Kernel.CreateBuilder();

        //builder.Services.AddOpenAIChatCompletion(  // non-azure
        //    modelId: model,
        //    endpoint: new Uri(baseUrl),
        //    apiKey: apiKey
        //);
        builder.Services.AddAzureOpenAIChatCompletion(
            deploymentName: model,
            endpoint: baseUrl,
            apiKey: apiKey
        );

        var kernel = builder.Build();

        await SimpleAgentCall(kernel);
        // await AgentWithToolCall(kernel);
        // await AgentWithSessionCall(kernel);
    }

    private static async Task SimpleAgentCall(Kernel kernel)
    {
        Console.WriteLine("SimpleAgentCall");

        ChatCompletionAgent agent = new()
        {
            Name = "SimpleAgent",
            Instructions = "You are a helpful assistant. Keep answers short.",
            Kernel = kernel
        };

        await foreach (AgentResponseItem<ChatMessageContent> response in
            agent.InvokeAsync("Say hello in three languages"))
        {
            Console.WriteLine(response.Message.Content);
        }

        Console.WriteLine();
    }

    private static async Task AgentWithToolCall(Kernel kernel)
    {
        Console.WriteLine("AgentWithToolCall");

        kernel.Plugins.AddFromFunctions(
            "WeatherPlugin",
            [KernelFunctionFactory.CreateFromMethod(GetWeather)]);

        ChatCompletionAgent agent = new()
        {
            Name = "ToolAgent",
            Instructions = "You are a helpful assistant. Keep answers short.",
            Kernel = kernel,
            Arguments = new KernelArguments(new PromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
            })
        };

        await foreach (AgentResponseItem<ChatMessageContent> response in
            agent.InvokeAsync("What is the weather like in Amsterdam?"))
        {
            Console.WriteLine(response.Message.Content);
        }

        Console.WriteLine();
    }

    [Description("Get the weather for a given location.")]
    [KernelFunction]
    static string GetWeather([Description("The location to get the weather for.")] string location)
        => $"The weather in {location} is cloudy with a high of 15°C.";


    private static async Task AgentWithSessionCall(Kernel kernel)
    {
        Console.WriteLine("AgentWithSessionCall");

        ChatCompletionAgent agent = new()
        {
            Name = "ConversationAgent",
            Instructions = "You are a friendly assistant. Keep your answers brief.",
            Kernel = kernel
        };

        // Create a session to maintain conversation history
        AgentThread thread = new ChatHistoryAgentThread();

        // First turn
        await foreach (AgentResponseItem<ChatMessageContent> response in
            agent.InvokeAsync("My name is Alice and I love hiking.", thread))
        {
            Console.WriteLine(response.Message.Content);
        }

        // Second turn - the agent remembers the user's name and hobby
        await foreach (AgentResponseItem<ChatMessageContent> response in
            agent.InvokeAsync("What do you remember about me?", thread))
        {
            Console.WriteLine(response.Message.Content);
        }

        Console.WriteLine();
    }
}
