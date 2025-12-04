namespace AIChatAssistantLab4.Models
{
    public class Chunk
    {
        public string Id { get; set; }
        public string Text { get; set; }
        public int Index { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new();
        public float[] Vector { get; set; }
    }
}
