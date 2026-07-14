using Microsoft.Extensions.Configuration;
using RecipeChecker.Domain.Entities;
using RecipeChecker.Domain.Interfaces;
using RecipeChecker.Domain.Models;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace RecipeChecker.Service.Services;

/// <summary>
/// OpenAI-backed kitchen assistant. Requires OpenAI:ApiKey in configuration
/// (or the OPENAI_API_KEY environment variable).
/// </summary>
public class AiService : IAiService
{
    private readonly HttpClient _http;
    private readonly string? _apiKey;
    private readonly string _model;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public AiService(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _apiKey = configuration["OpenAI:ApiKey"]
                  ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        _model = configuration["OpenAI:Model"] ?? "gpt-4o-mini";
        _http.BaseAddress ??= new Uri("https://api.openai.com/");
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    public async Task<AiChatResult> SuggestAsync(
        List<InventoryItem> inventory,
        List<Recipe> recipes,
        List<ChatTurn> history,
        string userMessage)
    {
        EnsureConfigured();

        var inventoryText = inventory.Count == 0
            ? "(the pantry is empty)"
            : string.Join("\n", inventory.Select(i => $"- {i.Name}: {i.Quantity:0.###} {i.Unit}"));

        var recipesText = recipes.Count == 0
            ? "(no recipes saved yet)"
            : string.Join("\n", recipes.Select(r =>
                $"- id={r.Id} \"{r.Name}\" (serves {r.Servings}) needs: " +
                string.Join(", ", r.Ingredients.Select(i => $"{i.Quantity:0.###} {i.Unit} {i.Name}"))));

        var systemPrompt =
            "You are a friendly kitchen assistant for a household recipe app. " +
            "You know the household's current pantry inventory and their saved recipes.\n\n" +
            $"PANTRY:\n{inventoryText}\n\nRECIPES:\n{recipesText}\n\n" +
            "Help the user decide what to cook. Prefer recipes whose ingredients are covered by the pantry, " +
            "and say what is missing when they are not. Only suggest recipe ids from the list above.\n" +
            "Respond with JSON only, in this exact shape: " +
            "{\"reply\": \"<your conversational answer>\", \"suggested_recipe_ids\": [<ids of recipes you recommend, may be empty>]}";

        var messages = new List<object> { new { role = "system", content = systemPrompt } };
        foreach (var turn in history.TakeLast(12))
            messages.Add(new { role = turn.Role == "assistant" ? "assistant" : "user", content = turn.Content });
        messages.Add(new { role = "user", content = userMessage });

        var payload = new
        {
            model = _model,
            messages,
            response_format = new { type = "json_object" },
            temperature = 0.7
        };

        var content = await PostChatAsync(payload);

        try
        {
            var parsed = JsonSerializer.Deserialize<SuggestPayload>(content, JsonOptions);
            return new AiChatResult(
                parsed?.Reply ?? content,
                parsed?.Suggested_Recipe_Ids ?? new List<int>());
        }
        catch (JsonException)
        {
            return new AiChatResult(content, new List<int>());
        }
    }

    public async Task<List<DetectedItem>> AnalyzePhotoAsync(byte[] imageBytes, string contentType)
    {
        EnsureConfigured();

        var dataUrl = $"data:{contentType};base64,{Convert.ToBase64String(imageBytes)}";

        var payload = new
        {
            model = _model,
            messages = new object[]
            {
                new
                {
                    role = "system",
                    content =
                        "You identify groceries in photos for a pantry-tracking app. " +
                        "List every distinct food or drink item you can see with an estimated quantity and a sensible unit " +
                        "(count, lb, oz, g, kg, gallon, dozen, etc.). Skip non-food items. " +
                        "Respond with JSON only: {\"items\": [{\"name\": \"...\", \"quantity\": <number>, \"unit\": \"...\"}]}"
                },
                new
                {
                    role = "user",
                    content = new object[]
                    {
                        new { type = "text", text = "What groceries are in this photo?" },
                        new { type = "image_url", image_url = new { url = dataUrl } }
                    }
                }
            },
            response_format = new { type = "json_object" },
            temperature = 0.2
        };

        var content = await PostChatAsync(payload);

        try
        {
            var parsed = JsonSerializer.Deserialize<PhotoPayload>(content, JsonOptions);
            return parsed?.Items?
                       .Where(i => !string.IsNullOrWhiteSpace(i.Name) && i.Quantity > 0)
                       .Select(i => new DetectedItem(i.Name.Trim(), i.Quantity, (i.Unit ?? "count").Trim()))
                       .ToList()
                   ?? new List<DetectedItem>();
        }
        catch (JsonException)
        {
            return new List<DetectedItem>();
        }
    }

    private async Task<string> PostChatAsync(object payload)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await _http.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            var detail = TryExtractError(body) ?? response.StatusCode.ToString();
            throw new InvalidOperationException($"OpenAI request failed: {detail}");
        }

        using var doc = JsonDocument.Parse(body);
        return doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;
    }

    private static string? TryExtractError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("error").GetProperty("message").GetString();
        }
        catch
        {
            return null;
        }
    }

    private void EnsureConfigured()
    {
        if (!IsConfigured)
            throw new InvalidOperationException(
                "OpenAI is not configured. Set the OPENAI_API_KEY environment variable " +
                "or add OpenAI:ApiKey to appsettings / user secrets.");
    }

    private sealed class SuggestPayload
    {
        public string? Reply { get; set; }
        public List<int>? Suggested_Recipe_Ids { get; set; }
    }

    private sealed class PhotoPayload
    {
        public List<PhotoItem>? Items { get; set; }
    }

    private sealed class PhotoItem
    {
        public string Name { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string? Unit { get; set; }
    }
}
