using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

var builder = WebApplication.CreateBuilder(args);

var cfg = builder.Configuration.GetSection("AI");
var provider = cfg["Provider"] ?? "OpenAI";

// Registra il Kernel con il connettore scelto
var kernelBuilder = Kernel.CreateBuilder();

if (provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase))
{
    var apiKey = builder.Configuration["AI:OpenAI:ApiKey"]
                 ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");

    var model = builder.Configuration["AI:OpenAI:Model"] ?? "gpt-4o-mini";

    if (!string.IsNullOrWhiteSpace(apiKey))
    {
        kernelBuilder.AddOpenAIChatCompletion(model, apiKey!);
    }
}
else if (provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
{
    var baseUrl = builder.Configuration["AI:Ollama:BaseUrl"] ?? "http://localhost:11434";
    var model = builder.Configuration["AI:Ollama:Model"] ?? "llama3";

    kernelBuilder.AddOllamaChatCompletion(model, new Uri(baseUrl));
}

var kernel = kernelBuilder.Build();
builder.Services.AddSingleton(kernel);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Endpoint minimale: un "agent" che puo' chiamare tool (estendibile)
app.MapPost("/chat", async (Kernel k, ChatRequest req) =>
{
    var chat = k.GetRequiredService<IChatCompletionService>();
    var history = new ChatHistory();

    history.AddSystemMessage("Sei un assistente utile e conciso.");
    history.AddUserMessage(req?.Message ?? "Ciao!");

    var result = await chat.GetChatMessageContentAsync(history, kernel: k);

    return Results.Ok(new { reply = result?.Content });
});

var weatherFunction = KernelFunctionFactory.CreateFromMethod(
    (string city) => MyWeatherApi(city),
    functionName: "GetWeather",
    description: "Ottiene il meteo corrente per una citta'"
);

var weatherPlugin = KernelPluginFactory.CreateFromFunctions("WeatherPlugin", [weatherFunction]);
kernel.Plugins.Add(weatherPlugin);

app.Run();

// Stub di esempio per il meteo; sostituisci con la tua integrazione
static Task<string> MyWeatherApi(string city)
{
    // Qui potresti chiamare un servizio esterno o una tua API
    var reply = $"Meteo per {city}: soleggiato, 25C";
    return Task.FromResult(reply);
}

// Modello semplice per la richiesta della chat
public sealed record ChatRequest(string? Message);
