using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Azure.AI.OpenAI;
using OpenAI.Chat;
using System.ClientModel;
using System.ComponentModel;


// Microsoft.Agents.AI AIAgent is used here to perform agentic LLM calls.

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
        //var client = new OpenAIClient(  // builds the provider connection. Endpoint is the only thing that differs between OpenAI and OpenRouter.
        //    new ApiKeyCredential(apiKey),
        //    new OpenAIClientOptions { Endpoint = new Uri(baseUrl) });

        var client = new AzureOpenAIClient(
            new Uri(baseUrl),
            new ApiKeyCredential(apiKey));

        var chatClient = client.GetChatClient(model);  // produces the OpenAI SDK's own ChatClient, not an IChatClient yet

        await SimpleAgentCall(chatClient);
        // await AgentWithToolCall(chatClient);
        // await AgentWithSessionCall(chatClient);
        // await WorkflowCall(chatClient);
        // await AgentWithHarnessCall(chatClient);


        // Notes:
        // Different providers have different ways of creating client (OpenAIClient, nthropicClient, Ollama integration, etc.)
        // OpenAIClient is a compatible standard way that is shared for non-OpenAI clients (OpenRouter in this case).

        // A MAF agent needs only an IChatClient; provider choice is about how you obtain that client.
        // MAF supports provider-specific integrations for OpenAI, Azure OpenAI, Azure AI Foundry, Anthropic, Ollama, and more.
        // Any provider that exposes an OpenAI-compatible API can use the OpenAI SDK (OpenAIClient) and is supported by MAF.

        // ChatClient - raw LLM call, stateless.
        // AIAgent - provides higher-level conversation/thread management.
    }

    private static async Task SimpleAgentCall(ChatClient chatClient)
    {
        Console.WriteLine("SimpleAgentCall");

        // Build a Microsoft Agent Framework on top of chat client:
        AIAgent agent = chatClient
            .AsIChatClient()   // adapts ChatClient to the IChatClient interface
            .AsAIAgent(        // wraps that IChatClient into MAF AIAgent with instructions and a name
                instructions: "You are a helpful assistant. Keep answers short.",
                name: "SimpleAgent");

        Console.WriteLine(await agent.RunAsync("Say hello in three languages"));
        Console.WriteLine();
    }

    private static async Task AgentWithToolCall(ChatClient chatClient)
    {
        Console.WriteLine("AgentWithToolCall");

        AIAgent agent = chatClient
            .AsIChatClient()
            .AsAIAgent(
                instructions: "You are a helpful assistant. Keep answers short.",
                name: "ToolAgent",
                tools: [AIFunctionFactory.Create(GetWeather)]);

        Console.WriteLine(await agent.RunAsync("What is the weather like in Amsterdam?"));
        Console.WriteLine();
    }

    [Description("Get the weather for a given location.")]
    static string GetWeather([Description("The location to get the weather for.")] string location)
        => $"The weather in {location} is cloudy with a high of 15°C.";


    private static async Task AgentWithSessionCall(ChatClient chatClient)
    {
        Console.WriteLine("AgentWithSessionCall");

        AIAgent agent = chatClient
            .AsIChatClient()
            .AsAIAgent(
                instructions: "You are a friendly assistant. Keep your answers brief.",
                name: "ConversationAgent");

        // Create a session to maintain conversation history
        AgentSession session = await agent.CreateSessionAsync();

        // First turn
        Console.WriteLine(await agent.RunAsync("My name is Alice and I love hiking.", session));

        // Second turn - the agent remembers the user's name and hobby
        Console.WriteLine(await agent.RunAsync("What do you remember about me?", session));
        Console.WriteLine();
    }

    // Workflow with 3 executors:
    private static async Task WorkflowCall(ChatClient chatClient)
    {
        // Workflow:
        // Step 1: Summarize the text
        // Step 2: Convert text to uppercase
        // Step 3: Reverse the string and yield output

        Console.WriteLine("WorkflowCall");

        // LLm executor:
        LlmExecutor summarize = new(chatClient.AsIChatClient());

        // Function bound as an executor:
        Func<string, string> uppercaseFunc = s => s.ToUpperInvariant();
        var uppercase = uppercaseFunc.BindAsExecutor("UppercaseExecutor");

        // Custom executor:
        ReverseTextExecutor reverse = new();

        // Build the workflow:
        var workflow = new WorkflowBuilder(summarize)
            .AddEdge(summarize, uppercase)
            .AddEdge(uppercase, reverse)
            .WithOutputFrom(reverse)
            .Build();

        string text = "The first programmable, general-purpose electronic computer, ENIAC, was completed in 1945 in the United States." +
            "Developed by John Mauchly and J. Presper Eckert, it weighed approximately 30 tons and occupied an entire room." +
            "ENIAC performed thousands of calculations per second, revolutionizing computing and laying the foundation for" +
            "modern computer technology worldwide.";

        await using Run run = await InProcessExecution.RunAsync(workflow, text);
        foreach (WorkflowEvent evt in run.NewEvents)
        {
            if (evt is ExecutorCompletedEvent executorComplete)
            {
                Console.WriteLine($"{executorComplete.ExecutorId}: {executorComplete.Data}");
            }
        }

        Console.WriteLine();
    }

    // Custom executor that uses LLM call:
    class LlmExecutor(IChatClient chatClient) : Executor<string, string>("LlmExecutor")
    {
        public override async ValueTask<string> HandleAsync(
            string message,
            IWorkflowContext context,
            CancellationToken cancellationToken = default)
        {
            ChatResponse response = await chatClient.GetResponseAsync(
                "Summarize text into few words using no more than 10 tokens: " + message,
                new ChatOptions { MaxOutputTokens = 10 },
                cancellationToken: cancellationToken);

            return response.Text;
        }
    }

    // Custom executor that does not use LLM call:
    class ReverseTextExecutor() : Executor<string, string>("ReverseTextExecutor")
    {
        public override ValueTask<string> HandleAsync(
            string message,
            IWorkflowContext context,
            CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(string.Concat(message.Reverse()));
        }
    }


    private static async Task AgentWithHarnessCall(ChatClient chatClient)
    {
        Console.WriteLine("AgentWithHarnessCall");

        // Build a Microsoft Agent Framework on top of chat client:
        AIAgent agent = chatClient
            .AsIChatClient()
            .AsHarnessAgent();  // adds harness behavior - such as planning, task tracking, and coordinating turns.

        // A session carries the harness state (plan, todos, history) across turns:
        AgentSession session = await agent.CreateSessionAsync();

        Console.WriteLine("Harness agent ready. Type 'exit' to quit.");
        while (true)
        {
            Console.Write("> ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            // Stream this turn's output as the harness plans and works through the request.
            await foreach (var update in agent.RunStreamingAsync(input, session))
            {
                Console.Write(update);
            }

            Console.WriteLine();
        }
    }
}
