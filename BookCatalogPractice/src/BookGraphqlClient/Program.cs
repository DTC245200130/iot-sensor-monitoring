using System.Net.Http.Json;
using System.Text.Json;

var baseUrl = args.Length > 0 ? args[0] : "http://localhost:5200";
using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

await SendQueryAsync(http, "A: chỉ id, title", "{ books { id title } }");
await SendQueryAsync(http, "B: đủ 5 trường", "{ books { id title author year genre } }");
await SendQueryAsync(http, "C: field không hỗ trợ (price)", "{ books { id price } }");

static async Task SendQueryAsync(HttpClient http, string title, string query)
{
    Console.WriteLine($"=== {title} ===");
    try
    {
        var resp = await http.PostAsJsonAsync("/graphql", new ClientRequest(query));
        var body = await resp.Content.ReadFromJsonAsync<ClientResponse>();
        Console.WriteLine($"HTTP {(int)resp.StatusCode}");

        if (!resp.IsSuccessStatusCode)
            Console.WriteLine("Errors: " + string.Join("; ", body?.Errors ?? Array.Empty<string>()));
        else
            Console.WriteLine(JsonSerializer.Serialize(body?.Data, new JsonSerializerOptions { WriteIndented = true }));
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine("Không kết nối được server: " + ex.Message);
    }
}

record ClientRequest(string Query);

record ClientResponse(JsonElement? Data, string[]? Errors);
