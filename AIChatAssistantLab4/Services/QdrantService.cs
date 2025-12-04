using AIChatAssistantLab4.Models;
using System.Net.Http.Json;
using System.Text.Json;

namespace AIChatAssistantLab4.Services
{
    public class QdrantService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;
        private readonly string _baseUrl;
        private readonly string _collection;
        private readonly int _vectorSize;

        public QdrantService(IHttpClientFactory httpFactory, IConfiguration config)
        {
            _http = httpFactory.CreateClient();
            _config = config;
            _baseUrl = _config["Qdrant:Url"].TrimEnd('/');
            _collection = _config["Qdrant:CollectionName"];
            _vectorSize = int.Parse(_config["Qdrant:VectorSize"] ?? "1536");
        }

        public async Task EnsureCollectionExistsAsync()
        {
            var url = $"{_baseUrl}/collections/{_collection}";
            var r = await _http.GetAsync(url);
            if (r.IsSuccessStatusCode) return;

            var body = new
            {
                vectors = new { size = _vectorSize, distance = "Cosine" }
            };

            await _http.PutAsJsonAsync($"{_baseUrl}/collections/{_collection}", body);
        }

        public async Task UpsertChunksAsync(List<Chunk> chunks)
        {
            var points = chunks.Select(c => new
            {
                id = c.Id,
                vector = c.Vector,
                payload = new { text = c.Text, index = c.Index }
            }).ToList();

            var body = new { points = points };
            await _http.PostAsJsonAsync($"{_baseUrl}/collections/{_collection}/points?wait=true", body);
        }

        public async Task<List<Chunk>> SearchAsync(float[] vector, int top = 5)
        {
            var body = new
            {
                vector = vector,
                limit = top,
                with_payload = true
            };

            var resp = await _http.PostAsJsonAsync($"{_baseUrl}/collections/{_collection}/points/search", body);
            resp.EnsureSuccessStatusCode();
            var json = await resp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            var results = new List<Chunk>();
            foreach (var el in doc.RootElement.GetProperty("result").EnumerateArray())
            {
                var id = el.GetProperty("id").GetString();
                var payload = el.GetProperty("payload");
                var text = payload.GetProperty("text").GetString();
                var index = payload.GetProperty("index").GetInt32();
                results.Add(new Chunk { Id = id, Text = text, Index = index });
            }
            return results;
        }
    }
}
