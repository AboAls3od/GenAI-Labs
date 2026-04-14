using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;

namespace SmartAIConsole
{
    internal class App
    {
        private const string KEY = "API/Key";
        private static readonly HttpClient http = new HttpClient();

        static async Task Main()
        {
            http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", KEY);

            await RunMenu();
        }

        static async Task RunMenu()
        {
            bool running = true;

            while (running)
            {
                ShowMenu();
                string input = Console.ReadLine();

                switch (input)
                {
                    case "1":
                        await HandleSinglePrompt();
                        break;

                    case "2":
                        await HandleChatSession();
                        break;

                    case "3":
                        await HandleImageCreation();
                        break;

                    case "0":
                        running = false;
                        break;

                    default:
                        Console.WriteLine("Invalid choice");
                        break;
                }
            }
        }

        static void ShowMenu()
        {
            Console.WriteLine("\n^^^^^^^^^^^^^^ SMART AI TOOL ^^^^^^^^^^^^^^");
            Console.WriteLine("1 - Ask AI (Single Prompt)");
            Console.WriteLine("2 - Chat Mode");
            Console.WriteLine("3 - Create Image");
            Console.WriteLine("0 - Exit");
            Console.Write("Your choice: ");
        }

        // +++++++++++++++++ TEXT +++++++++++++++++++

        static async Task HandleSinglePrompt()
        {
            Console.Write("\nWrite your question: ");
            string userText = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(userText))
                return;

            var msgs = new List<object>
            {
                new { role = "user", content = userText }
            };

            string result = await SendChat(msgs);
            Console.WriteLine($"\nAI:\n{result}");
        }

        // -------------------- CHAT --------------------------

        static async Task HandleChatSession()
        {
            Console.WriteLine("\n💬 Chat started (empty message = exit)");

            var history = new List<object>
            {
                new { role = "system", content = "You are a smart helpful assistant." }
            };

            while (true)
            {
                Console.Write("\nYou: ");
                string msg = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(msg))
                    break;

                history.Add(new { role = "user", content = msg });

                string reply = await SendChat(history);
                Console.WriteLine("AI: " + reply);

                history.Add(new { role = "assistant", content = reply });
            }
        }

        // ******************** API CALL ***********************

        static async Task<string> SendChat(List<object> msgs)
        {
            var payload = new
            {
                model = "gpt-5-mini",
                messages = msgs
            };

            string json = JsonSerializer.Serialize(payload);
            var body = new StringContent(json, Encoding.UTF8, "application/json");

            HttpResponseMessage res =
                await http.PostAsync("https://api.openai.com/v1/chat/completions", body);

            string data = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
                return $"Error: {res.StatusCode}\n{data}";

            using JsonDocument doc = JsonDocument.Parse(data);

            return doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();
        }

        // ================= IMAGE =================

        static async Task HandleImageCreation()
        {
            Console.Write("\nDescribe image: ");
            string desc = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(desc))
                return;

            var payload = new
            {
                model = "gpt-image-1-mini",
                prompt = desc,
                size = "1024x1024"
            };

            string json = JsonSerializer.Serialize(payload);
            var body = new StringContent(json, Encoding.UTF8, "application/json");

            var res = await http.PostAsync("https://api.openai.com/v1/images/generations", body);
            string data = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
            {
                Console.WriteLine($" Error: {res.StatusCode}");
                return;
            }

            try
            {
                using JsonDocument doc = JsonDocument.Parse(data);

                string img64 = doc.RootElement
                    .GetProperty("data")[0]
                    .GetProperty("b64_json")
                    .GetString();

                byte[] bytes = Convert.FromBase64String(img64);

                string path = $"img_{DateTime.Now.Ticks}.png";
                File.WriteAllBytes(path, bytes);

                Console.WriteLine($" Saved: {Path.GetFullPath(path)}");
            }
            catch
            {
                Console.WriteLine(" Error processing image");
            }
        }
    }
}