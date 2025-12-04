using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AIChatAssistantLab4.Models;

namespace AIChatAssistantLab4.Services
{
    public class OpenAIService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;
        private readonly string _apiKey;

        public OpenAIService(IConfiguration config, IHttpClientFactory httpFactory)
        {
            _config = config;
            _apiKey = _config["OpenAI:ApiKey"];
            _http = httpFactory.CreateClient();
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        }

        public async Task<float[]> CreateEmbeddingAsync(string input)
        {
            var model = _config["OpenAI:EmbeddingModel"] ?? "text-embedding-3-small";
            var body = new { model = model, input = input };
            var resp = await _http.PostAsync("https://api.openai.com/v1/embeddings",
                new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"));

            var json = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var arr = doc.RootElement.GetProperty("data")[0].GetProperty("embedding").EnumerateArray();
            var list = arr.Select(x => (float)x.GetDouble()).ToArray();
            return list;
        }

        public async Task<string> ChatWithContextAsync(string userQuestion, List<string> contexts)
        {
            var model = _config["OpenAI:ChatModel"] ?? "gpt-4o-mini";

            // Build messages: system prompt + context + user question
            var systemPrompt = "You are a helpful assistant. Use the provided context to answer the question.";
            var contextText = string.Join("\n\n---\n\n", contexts);

            var messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = $"Context:\n{contextText}\n\nQuestion: {userQuestion}" }
            };

            var body = new { model = model, messages = messages };

            var resp = await _http.PostAsync("https://api.openai.com/v1/chat/completions",
                new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"));

            var json = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return content;
        }
    }
}
