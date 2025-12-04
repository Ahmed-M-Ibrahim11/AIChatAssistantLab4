using AIChatAssistantLab4.Services;
using Microsoft.AspNetCore.Mvc;

namespace AIChatAssistantLab4.Controllers
{
    public class RagController : Controller
    {
        private readonly OpenAIService _openAi;
        private readonly QdrantService _qdrant;

        public RagController(OpenAIService openAi, QdrantService qdrant)
        {
            _openAi = openAi;
            _qdrant = qdrant;
        }

        [HttpGet]
        public IActionResult Chat() => View();

        [HttpPost]
        public async Task<IActionResult> Chat(string question)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                ModelState.AddModelError("", "Please enter a question.");
                return View();
            }

            // 1) embed question
            var qVec = await _openAi.CreateEmbeddingAsync(question);

            // 2) search qdrant
            var topChunks = await _qdrant.SearchAsync(qVec, top: 5);

            // 3) assemble contexts (take text fields)
            var contexts = topChunks.Select(c => c.Text).ToList();

            // 4) ask chat model with contexts
            var answer = await _openAi.ChatWithContextAsync(question, contexts);

            ViewBag.Question = question;
            ViewBag.Answer = answer;
            ViewBag.Contexts = contexts;
            return View();
        }
    }
}
