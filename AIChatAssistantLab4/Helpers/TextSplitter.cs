using System.Text;
using AIChatAssistantLab4.Models;

namespace AIChatAssistantLab4.Helpers
{
    public static class TextSplitter
    {
        // fixed-size chunks with overlap
        public static List<Chunk> SplitText(string text, int chunkSize = 800, int overlap = 200)
        {
            var chunks = new List<Chunk>();
            int start = 0;
            int idx = 0;
            while (start < text.Length)
            {
                int length = Math.Min(chunkSize, text.Length - start);
                var piece = text.Substring(start, length).Trim();
                chunks.Add(new Chunk
                {
                    Id = Guid.NewGuid().ToString(),
                    Text = piece,
                    Index = idx++
                });

                start += chunkSize - overlap;
            }
            return chunks;
        }
    }
}
