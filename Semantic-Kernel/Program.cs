using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using System.ComponentModel;


// Microsoft.SemanticKernel Kernel and IChatCompletionService are used here to perform LLM calls.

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

        await SimpleLLMCall(kernel);
        // await PromptFunctionCall(kernel);
        // await PromptFunctionCallViaPlugin(kernel);
        // await NativeFunctionCallViaPlugin(kernel);
        // await NativeFunctionCallViaPlugin2(kernel);
        // await CallWithHistory(kernel);
    }

    private static async Task SimpleLLMCall(Kernel kernel)
    {
        Console.WriteLine("SimpleLLMCall");

        FunctionResult result = await kernel.InvokePromptAsync("Say hello in three languages");
        Console.WriteLine(result);
        Console.WriteLine();
    }

    private static async Task PromptFunctionCall(Kernel kernel)
    {
        Console.WriteLine("PromptFunctionCall");

        string prompt = "Say hello to {{$name}} in three languages";
        KernelFunction greetFunction = kernel.CreateFunctionFromPrompt(prompt);

        var result1 = await kernel.InvokeAsync(greetFunction,
            new KernelArguments { ["name"] = "John" });

        var result2 = await kernel.InvokeAsync(greetFunction,
            new KernelArguments { ["name"] = "Alice" });

        Console.WriteLine("result1:");
        Console.WriteLine(result1);
        Console.WriteLine("result2:");
        Console.WriteLine(result2);
        Console.WriteLine();
    }

    private static async Task PromptFunctionCallViaPlugin(Kernel kernel)
    {
        Console.WriteLine("PromptFunctionCallViaPlugin");

        string input = "The Amazon Rainforest is the largest tropical rainforest in the world," +
            "covering approximately 5.5 million square kilometers across nine South American countries and territories." +
            "Most of the forest lies within Brazil, but significant portions extend into Peru, Colombia, and neighboring" +
            "countries. The region contains an extraordinary variety of plants and animals, many of which are found nowhere" +
            "else on Earth. The Amazon River, one of the world's largest rivers by discharge, flows through the rainforest" +
            "and supports its complex ecosystem. Despite its ecological importance, the Amazon faces serious threats from" +
            "deforestation, agricultural expansion, mining, and climate change, which endanger biodiversity and affect" +
            "global climate patterns.";

        var pluginDirectory = Path.Combine(
            AppContext.BaseDirectory,
            "Plugins",
            "SummarizePlugin");
        kernel.ImportPluginFromPromptDirectory(pluginDirectory);

        var result = await kernel.InvokeAsync(
            pluginName: "SummarizePlugin",
            functionName: "Summarize",
            arguments: new KernelArguments() { ["input"] = input });

        Console.WriteLine(result);
        Console.WriteLine();
    }

    // LLM tool-selection process decides to call the function:
    private static async Task NativeFunctionCallViaPlugin(Kernel kernel)
    {
        Console.WriteLine("NativeFunctionCallViaPlugin");

        //kernel.Plugins.AddFromType<WeatherPlugin>("WeatherPlugin")  // use it if function is placed in class WeatherPlugin

        kernel.Plugins.AddFromFunctions(
            "WeatherPlugin",
            [KernelFunctionFactory.CreateFromMethod(GetWeather)]);

        var settings = new PromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
        };
        var result = await kernel.InvokePromptAsync("What is the weather like in Amsterdam?", new(settings));

        Console.WriteLine(result);
        Console.WriteLine();
    }

    // Bypass the LLM tool-selection process and invoke the function directly:
    private static async Task NativeFunctionCallViaPlugin2(Kernel kernel)
    {
        Console.WriteLine("NativeFunctionCallViaPlugin2");

        KernelFunction weatherFunction = KernelFunctionFactory.CreateFromMethod(GetWeather);

        kernel.Plugins.AddFromFunctions(
            "WeatherPlugin",
            [weatherFunction]);

        var result = await kernel.InvokeAsync(
            "WeatherPlugin",
            "GetWeather",
            new KernelArguments
            {
                ["location"] = "Amsterdam"
            });

        Console.WriteLine(result);
        Console.WriteLine();
    }

    [KernelFunction]
    [Description("Get the weather for a given location.")]
    static string GetWeather([Description("The location to get the weather for.")] string location)
        => $"The weather in {location} is cloudy with a high of 15°C.";



    private static async Task CallWithHistory(Kernel kernel)
    {
        Console.WriteLine("CallWithHistory");

        IChatCompletionService chatService =
            kernel.GetRequiredService<IChatCompletionService>();

        ChatHistory chatHistory = new(
            systemMessage: "You are a friendly assistant. Keep your answers brief.");

        chatHistory.AddUserMessage("My name is Alice and I love hiking.");
        ChatMessageContent firstResponse =
            await chatService.GetChatMessageContentAsync(chatHistory);
        chatHistory.Add(firstResponse);
        Console.WriteLine(firstResponse.Content);

        chatHistory.AddUserMessage("What do you remember about me?");
        ChatMessageContent secondResponse =
            await chatService.GetChatMessageContentAsync(chatHistory);
        chatHistory.Add(secondResponse);
        Console.WriteLine(secondResponse.Content);
        Console.WriteLine();
    }
}
