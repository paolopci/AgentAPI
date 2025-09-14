using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

Console.Write("What should the post be about? ");
var topic = args.Length > 0
    ? string.Join(" ", args)
    : (Environment.GetEnvironmentVariable("TOPIC") ?? Console.ReadLine() ?? string.Empty);

int maxLen = 280;
string model = "gpt-4o-mini";

string prompt = $@"You are an expert social media manager, and you excel at crafting viral and highly engaging posts for X (Twitter).

Your task is to generate one post that is concise, impactful, and tailored to the topic provided by the user.
Avoid using hashtags and lots of emojis (a few emojis are okay, but not too many).

Keep the post short and focused. Structure it in a clean, readable way using line breaks and empty lines when helpful.
Respect a maximum of {maxLen} characters. Return only the post text without quotes or markdown.

Here's the topic provided by the user for which you need to generate a post:
<topic>
{topic}
</topic>";

var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("Missing OPENAI_API_KEY environment variable.");
    return;
}

var payload = new { model, input = prompt };

using var http = new HttpClient();
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

var resp = await http.PostAsync(
    "https://api.openai.com/v1/responses",
    new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
);

var raw = await resp.Content.ReadAsStringAsync();
if (!resp.IsSuccessStatusCode)
{
    Console.Error.WriteLine(raw);
    return;
}

var parsed = JsonSerializer.Deserialize<ResponsesEnvelope>(raw);
var text = (parsed?.OutputText ?? string.Empty).Trim();
if (text.Length > maxLen) text = text[..maxLen];

Console.WriteLine(text);

record ResponsesEnvelope([property: JsonPropertyName("output_text")] string? OutputText);
