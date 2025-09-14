using OpenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.UserSecrets;
using OpenAI.Responses;

// Ask for the post topic from args, env, or stdin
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

// Load API key from user-secrets (same UserSecretsId as Agent.API) or environment variables
var config = new ConfigurationBuilder()
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables()
    .Build();

var apiKey = config["AI:OpenAI:ApiKey"]
             ?? config["OPENAI_API_KEY"];
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("Missing OpenAI API Key (set user-secret AI:OpenAI:ApiKey or env OPENAI_API_KEY).");
    return;
}

var client = new OpenAIClient(apiKey);

// Use the official OpenAI .NET SDK (Responses API)
var responses = client.GetOpenAIResponseClient(model);
var result = await responses.CreateResponseAsync(prompt, new ResponseCreationOptions());

// Extract the generated text and enforce max length safety
var text = (result.Value?.GetOutputText() ?? string.Empty).Trim();
if (text.Length > maxLen) text = text[..maxLen];

Console.WriteLine(text);
