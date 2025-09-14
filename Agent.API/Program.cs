// Program.cs semplice: POST /xpost -> chiama OpenAI /v1/responses via HttpClient e ritorna testo pronto per X
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.UserSecrets;

var builder = WebApplication.CreateBuilder(args);
// Carica anche gli user-secrets indipendentemente dall'ambiente
builder.Configuration.AddUserSecrets<Program>(optional: true);

var app = builder.Build();

// Pagina di benvenuto: semplice form per testare /xpost
app.MapGet("/", () => Results.Content(@"<!doctype html>
<html lang=it><meta charset=utf-8><title>X Post Generator</title>
<style>body{font-family:system-ui,Segoe UI,Roboto,Arial;margin:2rem;max-width:780px}label{display:block;margin:.5rem 0}input{width:100%;padding:.5rem}button{padding:.5rem 1rem;margin-top:.5rem}pre{background:#f6f8fa;padding:1rem;white-space:pre-wrap}</style>
<h1>X Post Generator</h1>
<p>Inserisci solo il <b>Topic</b> e premi Generate. La pagina invia una POST a <code>/xpost</code>.</p>
<form id=f>
  <label>Topic <input name=topic required placeholder='Es. Open LLMs at home'></label>
  <button type=submit>Generate</button>
  <pre id=out></pre>
</form>
<script>
const f=document.getElementById('f');
const out=document.getElementById('out');
f.addEventListener('submit', async (e)=>{
  e.preventDefault();
  out.textContent='Generating...';
  const data={ topic:f.topic.value };
  try{
    const r=await fetch('/xpost',{
      method:'POST',
      headers:{'Content-Type':'application/json'},
      body:JSON.stringify(data)
    });
    const j=await r.json();
    out.textContent = j.post || JSON.stringify(j,null,2);
  }catch(err){
    out.textContent=String(err);
  }
});
</script>
", "text/html; charset=utf-8"));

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
    if (string.IsNullOrWhiteSpace(text))
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            text = TryExtractText(doc) ?? string.Empty;
        }
        catch { /* ignore parse fallback errors */ }
    }
    if (text.Length > maxLen) text = text[..maxLen];

    return Results.Ok(new { post = text });
});

static string BuildPrompt(XPostRequest req, int maxLen)
{
    var topic = req.Topic ?? string.Empty;
    return $@"You are an expert social media manager, and you excel at crafting viral and highly engaging posts for X (Twitter).

Your task is to generate one post that is concise, impactful, and tailored to the topic provided by the user.
Avoid using hashtags and lots of emojis (a few emojis are okay, but not too many).

Keep the post short and focused. Structure it in a clean, readable way using line breaks and empty lines when helpful.
Respect a maximum of {maxLen} characters. Return only the post text without quotes or markdown.

Here's the topic provided by the user for which you need to generate a post:
<topic>
{topic}
</topic>";
}

static string? TryExtractText(JsonDocument doc)
{
    var root = doc.RootElement;
    if (root.TryGetProperty("output_text", out var ot) && ot.ValueKind == JsonValueKind.String)
        return ot.GetString();

    if (root.TryGetProperty("output", out var output) && output.ValueKind == JsonValueKind.Array && output.GetArrayLength() > 0)
    {
        var first = output[0];
        if (first.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
        {
            var sb = new StringBuilder();
            foreach (var item in content.EnumerateArray())
            {
                if (item.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                {
                    sb.AppendLine(t.GetString());
                }
            }
            var s = sb.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(s)) return s;
        }
    }

    if (root.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0)
    {
        var c0 = choices[0];
        if (c0.TryGetProperty("message", out var msg) && msg.TryGetProperty("content", out var mc) && mc.ValueKind == JsonValueKind.String)
            return mc.GetString();
    }

    return null;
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
