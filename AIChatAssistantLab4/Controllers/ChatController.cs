
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AIChatAssistantLab4.Controllers
{
    public class ChatController : Controller
    {
        private static readonly string apiKey = "my Api key";
        private static List<Dictionary<string, object>> chatHistory = new List<Dictionary<string, object>>();

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(string message, IFormFile file, IFormFile image)
        {
            if (string.IsNullOrEmpty(message) && file == null && image == null)
            {
                return Json(new { error = "Please enter a message, upload a file, or upload an image." });
            }

            var messages = new List<Dictionary<string, object>>
            {
                new Dictionary<string, object>
                {
                    { "role", "user" },
                    { "content", new List<object>() }
                }
            };

            // Handle image
            if (image != null && image.Length > 0)
            {
                using (var memoryStream = new MemoryStream())
                {
                    await image.CopyToAsync(memoryStream);
                    var imageBytes = memoryStream.ToArray();
                    var base64Image = Convert.ToBase64String(imageBytes);
                    var mimeType = image.ContentType;

                    var imageContent = new Dictionary<string, object>
                    {
                        { "type", "image_url" },
                        { "image_url", new Dictionary<string, object>
                            {
                                { "url", $"data:{mimeType};base64,{base64Image}" },
                                { "detail", "high" }
                            }
                        }
                    };

                    ((List<object>)messages[0]["content"]).Add(imageContent);
                }
            }

            // Handle text message
            if (!string.IsNullOrEmpty(message))
            {
                var textContent = new Dictionary<string, object>
                {
                    { "type", "text" },
                    { "text", message }
                };

                ((List<object>)messages[0]["content"]).Add(textContent);
            }

            // Handle file
            if (file != null && file.Length > 0)
            {
                string fileId = await UploadFileToOpenAI(file);
                if (!string.IsNullOrEmpty(fileId))
                {
                    var fileContent = new Dictionary<string, object>
                    {
                        { "type", "file" },
                        { "file_id", fileId }
                    };

                    ((List<object>)messages[0]["content"]).Add(fileContent);
                }
                else
                {
                    return Json(new { error = "Failed to upload file to OpenAI." });
                }
            }

            // Add messages to chat history
            chatHistory.AddRange(messages);

            // Send chat completion request
            var postData = new
            {
                model = "gpt-4o-mini",
                messages = chatHistory,
                temperature = 0.7,
                max_tokens = 500
            };

            string apiUrl = "https://api.openai.com/v1/chat/completions";

            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                var content = new StringContent(JsonSerializer.Serialize(postData), Encoding.UTF8, "application/json");
                var response = await client.PostAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    var responseData = JsonSerializer.Deserialize<Dictionary<string, object>>(await response.Content.ReadAsStringAsync());
                    if (responseData != null && responseData.ContainsKey("choices"))
                    {
                        var choices = (JsonElement)responseData["choices"];
                        var botMessage = choices[0].GetProperty("message").GetProperty("content").GetString();

                        chatHistory.Add(new Dictionary<string, object>
                        {
                            { "role", "assistant" },
                            { "content", botMessage }
                        });

                        return Json(new { response = botMessage });
                    }
                }
            }

            return Json(new { error = "Failed to connect to API." });
        }

        private async Task<string> UploadFileToOpenAI(IFormFile file)
        {
            string fileApiUrl = "https://api.openai.com/v1/files";

           
            if (Path.GetExtension(file.FileName).ToLower() != ".jsonl")
            {
                throw new Exception("File must be a .jsonl file.");
            }

            
            if (file.Length > 4 * 1024 * 1024) 
            {
                throw new Exception("File size exceeds the 4MB limit.");
            }

            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

            using var content = new MultipartFormDataContent();
            try
            {
                
                using var fileStream = file.OpenReadStream();
                var fileContent = new StreamContent(fileStream);
                fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/jsonl+json");

                content.Add(fileContent, "file", file.FileName);
                content.Add(new StringContent("fine-tune"), "purpose");

                
                var response = await client.PostAsync(fileApiUrl, content);

               
                var responseBody = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Response: {responseBody}");

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"API Error: {responseBody}");
                }

               
                var responseData = JsonSerializer.Deserialize<JsonElement>(responseBody);
                if (responseData.TryGetProperty("id", out var idProperty))
                {
                    return idProperty.GetString();
                }

                throw new Exception("File ID not found in response.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Upload failed: {ex.Message}");
                throw; 
            }
        }
    }
}