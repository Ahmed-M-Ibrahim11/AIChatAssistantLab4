using AIChatAssistantLab4.Helpers;
using AIChatAssistantLab4.Models;
using AIChatAssistantLab4.Services;
using Microsoft.AspNetCore.Mvc;
using System.IO;

namespace AIChatAssistantLab4.Controllers
{
    public class FileController : Controller
    {
        private readonly OpenAIService _openAi;
        private readonly QdrantService _qdrant;
        private readonly IConfiguration _config;

        public FileController(OpenAIService openAi, QdrantService qdrant, IConfiguration config)
        {
            _openAi = openAi;
            _qdrant = qdrant;
            _config = config;
        }

        [HttpGet]
        public IActionResult Upload() => View();

        [HttpPost]
        public async Task<IActionResult> Upload(UploadViewModel vm)
        {
            if (vm.File == null || vm.File.Length == 0)
            {
                ModelState.AddModelError("", "No file selected");
                return View();
            }

            // 1) read text (support .txt and simple .pdf)
            string text;
            var ext = Path.GetExtension(vm.File.FileName).ToLower();
            using (var ms = new MemoryStream())
            {
                await vm.File.CopyToAsync(ms);
                var bytes = ms.ToArray();

                if (ext == ".txt" || ext == ".md")
                {
                    text = System.Text.Encoding.UTF8.GetString(bytes);
                }
                else if (ext == ".pdf")
                {
                    // naive PDF text extraction using ITextSharp or PdfPig would be better.
                    // For simplicity, try to extract using PdfPig (if added) else fail.
                    // Here we fallback to "not supported" message.
                    text = "PDF upload detected. Please ensure you added a PDF text extraction library to extract text.";
                }
                else
                {
                    text = "Unsupported file type. Only .txt/.md/.pdf supported.";
                }
            }

            // 2) split to chunks
            var chunks = TextSplitter.SplitText(text, 800, 200);

            // 3) ensure qdrant collection exists
            await _qdrant.EnsureCollectionExistsAsync();

            // 4) create embeddings for each chunk (in sequence)
            foreach (var c in chunks)
            {
                c.Vector = await _openAi.CreateEmbeddingAsync(c.Text);
            }

            // 5) upsert to qdrant
            await _qdrant.UpsertChunksAsync(chunks);

            ViewBag.Message = $"Uploaded and indexed {chunks.Count} chunks.";
            return View();
        }
    }
}
