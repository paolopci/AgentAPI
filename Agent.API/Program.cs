// Using di base per ASP.NET Core + Semantic Kernel
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;

// Crea il builder dell'applicazione Web (hosting + DI + config)
var builder = WebApplication.CreateBuilder(args);

// Legge la sezione di configurazione "AI" (appsettings.* oppure variabili d'ambiente)
// AI:Provider può essere "OpenAI" o "Ollama" (def: OpenAI)
var cfg = builder.Configuration.GetSection("AI");
var provider = cfg["Provider"] ?? "OpenAI";

// Costruisce il Kernel di Semantic Kernel in base al provider scelto
var kernelBuilder = Kernel.CreateBuilder();

if (provider.Equals("OpenAI", StringComparison.OrdinalIgnoreCase))
{
    // API key letta da configurazione o dalla variabile d'ambiente OPENAI_API_KEY
    var apiKey = builder.Configuration["AI:OpenAI:ApiKey"]
                 ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");

    // Modello di default per OpenAI (override in appsettings o env)
    var model = builder.Configuration["AI:OpenAI:Model"] ?? "gpt-4o-mini";

    if (!string.IsNullOrWhiteSpace(apiKey))
    {
        // Registra il servizio ChatCompletion per OpenAI
        kernelBuilder.AddOpenAIChatCompletion(model, apiKey!);
    }
}
else if (provider.Equals("Ollama", StringComparison.OrdinalIgnoreCase))
{
    // Config di Ollama: URL locale e modello (es. llama3, phi3, mistral, ecc.)
    var baseUrl = builder.Configuration["AI:Ollama:BaseUrl"] ?? "http://localhost:11434";
    var model = builder.Configuration["AI:Ollama:Model"] ?? "llama3";

    // Registra il servizio ChatCompletion per Ollama
    kernelBuilder.AddOllamaChatCompletion(model, new Uri(baseUrl));
}

var kernel = kernelBuilder.Build();
// Rende il Kernel disponibile tramite DI (singleton)
builder.Services.AddSingleton(kernel);

// Abilita Swagger/OpenAPI per esplorare e testare gli endpoint
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Endpoint minimale POST /chat:
// - Crea una chat history con un messaggio di sistema e quello dell'utente
// - Chiama il servizio di ChatCompletion del Kernel
// - Restituisce il testo di risposta
app.MapPost("/chat", async (Kernel k, ChatRequest req) =>
{
    var chat = k.GetRequiredService<IChatCompletionService>();
    var history = new ChatHistory();

    // Prompt di sistema di base (puoi specializzarlo)
    history.AddSystemMessage("Sei un assistente utile e conciso.");
    history.AddUserMessage(req?.Message ?? "Ciao!");

    var result = await chat.GetChatMessageContentAsync(history, kernel: k);

    return Results.Ok(new { reply = result?.Content });
});

// Esempio di "tool/function" esposta al Kernel: una funzione meteo
// - Viene impacchettata in un Plugin per poter essere richiamata dal modello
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
