using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var books = new List<Book>
{
    new(1, "Clean Code", "Robert C. Martin", 2008, "Programming"),
    new(2, "The Pragmatic Programmer", "Andrew Hunt", 1999, "Programming"),
    new(3, "Designing Data-Intensive Applications", "Martin Kleppmann", 2017, "Distributed Systems"),
    new(4, "Refactoring", "Martin Fowler", 1999, "Programming"),
    new(5, "Domain-Driven Design", "Eric Evans", 2003, "Architecture"),
};

app.MapGet("/", () => Results.Ok(new { service = "Book GraphQL API", graphql = "/graphql" }));

app.MapPost("/graphql", (GraphqlRequest request) =>
{
    var response = ExecuteQuery(request.Query, books);
    return response.HasErrors ? Results.BadRequest(response) : Results.Ok(response);
});

app.Run();

// Lấy tên các trường trong khối books { ... }
static List<string> ParseBookFields(string query)
{
    var normalized = Regex.Replace(query, @"\s+", " ").Trim();
    var match = Regex.Match(normalized, @"books\s*\{\s*([^}]*)\}");
    if (!match.Success) return new List<string>();
    return match.Groups[1].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Distinct()
        .ToList();
}

// Chọn đúng các trường được yêu cầu từ một cuốn sách
static Dictionary<string, object?> ShapeBook(Book b, List<string> fields)
{
    var result = new Dictionary<string, object?>();
    foreach (var f in fields)
    {
        result[f] = f switch
        {
            "id" => b.Id,
            "title" => b.Title,
            "author" => b.Author,
            "year" => b.Year,
            "genre" => b.Genre,
            _ => null
        };
    }
    return result;
}

static GraphqlResponse ExecuteQuery(string? query, List<Book> books)
{
    if (string.IsNullOrWhiteSpace(query))
        return GraphqlResponse.FromError("Query không được để trống.");

    var fields = ParseBookFields(query);
    if (fields.Count == 0)
        return GraphqlResponse.FromError("Không nhận diện được truy vấn dạng books { ... }.");

    var supported = new HashSet<string> { "id", "title", "author", "year", "genre" };
    var invalid = fields.Where(f => !supported.Contains(f)).ToList();
    if (invalid.Count > 0)
        return GraphqlResponse.FromError($"Field không hỗ trợ: {string.Join(", ", invalid)}");

    var list = books.Select(b => ShapeBook(b, fields)).ToList();
    return GraphqlResponse.FromData(new Dictionary<string, object?> { ["books"] = list });
}

record Book(int Id, string Title, string Author, int Year, string Genre);

record GraphqlRequest(string? Query);

record GraphqlResponse(Dictionary<string, object?>? Data, string[]? Errors)
{
    public bool HasErrors => Errors is { Length: > 0 };
    public static GraphqlResponse FromData(Dictionary<string, object?> data) => new(data, null);
    public static GraphqlResponse FromError(string message) => new(null, new[] { message });
}