// Program.cs semplice: POST /xpost -> chiama OpenAI /v1/responses via HttpClient e ritorna testo pronto per X
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// input -> POST a OpenAI /v1/responses -> output testo
app.MapPost("/xpost", async (XPostRequest req) =>
{
    var apiKey = builder.Configuration["AI:OpenAI:ApiKey"]
                 ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");
    if (string.IsNullOrWhiteSpace(apiKey))
        return Results.BadRequest("Missing OpenAI API Key (set OPENAI_API_KEY or AI:OpenAI:ApiKey)");

    int maxLen = (req.MaxLength.HasValue && req.MaxLength.Value > 0) ? req.MaxLength.Value : 280;
    string prompt = BuildPrompt(req, maxLen);

    var payload = new { model = req.Model ?? "gpt-4o-mini", input = prompt };

    using var http = new HttpClient();
    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

    var response = await http.PostAsync(
        "https://api.openai.com/v1/responses",
        new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
    );

    var raw = await response.Content.ReadAsStringAsync();
    if (!response.IsSuccessStatusCode)
        return Results.Text(raw, "application/json", Encoding.UTF8, (int)response.StatusCode);

    var parsed = JsonSerializer.Deserialize<ResponsesEnvelope>(raw);
    var text = (parsed?.OutputText ?? string.Empty).Trim();
    if (text.Length > maxLen) text = text[..maxLen];

    return Results.Ok(new { post = text });
});

// Helper prima delle dichiarazioni di tipo (richiesto dai top-level statements)
static string BuildPrompt(XPostRequest req, int maxLen)
{
    return $@"Sei un copywriter per X (Twitter).
Genera un singolo post breve, incisivo e naturale.
- Massimo {maxLen} caratteri
- Niente preamboli/markdown: solo il testo
Brief: {req.Topic}
Audience: {req.Audience}
Tono: {req.Tone}
CTA: {req.CallToAction}
Parole chiave: {req.Keywords}
Output: solo il testo del post, senza virgolette.";
}

app.Run();

// Request e Response models
public sealed record XPostRequest(
    string Topic,
    string? Audience,
    string? Tone,
    string? CallToAction,
    string? Keywords,
    int? MaxLength,
    string? Model
);

file sealed class ResponsesEnvelope
{
    [JsonPropertyName("output_text")] public string? OutputText { get; set; }
}
