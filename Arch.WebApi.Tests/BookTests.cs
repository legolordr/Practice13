using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace Arch.WebApi.Tests;

public class BookCrudTests(ApiFixture fixture)
{
    private readonly HttpClient _client = fixture.Api.CreateClient();
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    [Fact]
    public async Task CreateBook_ShouldReturnOkAndModel()
    {
        // Arrange
        var body = new BookBody
        {
            Name = "The Witcher",
            Author = "Andrzej Sapkowski",
            ReleaseDate = new DateOnly(1990, 1, 1)
        };

        // Act
        var response = await _client.PostAsJsonAsync("/books", body, Ct);

        if (response.StatusCode == HttpStatusCode.InternalServerError)
        {
            // Читаем текст ошибки целиком
            var errorDetail = await response.Content.ReadAsStringAsync(Ct);
            // Если это стандартная страница ошибок ASP.NET, там будет много текста.
            // Нам нужно найти "Inner Exception" или "SqliteException"
            throw new Exception($"Server Error 500: {errorDetail}");
        }

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var model = await response.Content.ReadFromJsonAsync<BookModel>(Ct);
        model.Should().NotBeNull();
        model!.Name.Should().Be(body.Name);
        model.Id.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task GetBookById_ShouldReturnOk_WhenExists()
    {
        // Arrange
        var createRes = await _client.PostAsJsonAsync("/books", new BookBody
        {
            Name = "Test Book",
            Author = "Author",
            ReleaseDate = null
        },
            Ct);
        var created = await createRes.Content.ReadFromJsonAsync<BookModel>(Ct);

        // Act
        var response = await _client.GetAsync($"/books/{created!.Id}",Ct);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var model = await response.Content.ReadFromJsonAsync<BookModel>(Ct);
        model!.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task GetAllBooks_WithSearch_ShouldReturnFilteredList()
    {
        // Arrange
        await _client.PostAsJsonAsync("/books", new BookBody
            {   Name = "UniqueName",
                Author = "A1",
                ReleaseDate = null
            },
            Ct);
        await _client.PostAsJsonAsync("/books", new BookBody
            {   Name = "Other",
                Author = "A2",
                ReleaseDate = null
            },
            Ct);

        // Act
        var response = await _client.GetAsync("/books?search=Unique",Ct);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var books = await response.Content.ReadFromJsonAsync<List<BookModel>>(Ct);
        books.Should().ContainSingle();
        books!.First().Name.Should().Be("UniqueName");
    }

    [Fact]
    public async Task UpdateBook_ShouldModifyExistingRecord()
    {
        // Arrange
        var createRes = await _client.PostAsJsonAsync("/books", new BookBody
        {
            Name = "Old Name",
            Author = "Author",
            ReleaseDate = null
        },
        Ct);
        var created = await createRes.Content.ReadFromJsonAsync<BookModel>(Ct);
        var updateBody = new BookBody {
            Name = "New Name",
            Author = "New Author",
            ReleaseDate = null
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/books/{created!.Id}", updateBody,Ct);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<BookModel>(Ct);
        updated!.Name.Should().Be("New Name");
        updated.Author.Should().Be("New Author");
    }

    [Fact]
    public async Task DeleteBook_ShouldReturnNoContent_AndMakeItUnreachable()
    {
        // Arrange
        var createRes = await _client.PostAsJsonAsync("/books", new BookBody
        {
            Name = "To Delete",
            Author = "Author",
            ReleaseDate = null
        },Ct);
        var created = await createRes.Content.ReadFromJsonAsync<BookModel>(Ct);

        // Act - Delete
        var deleteRes = await _client.DeleteAsync($"/books/{created!.Id}",Ct);
        deleteRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Act - Verify
        var getRes = await _client.GetAsync($"/books/{created.Id}",Ct);
        getRes.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}