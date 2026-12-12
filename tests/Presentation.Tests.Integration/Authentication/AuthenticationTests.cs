namespace CleanGraphQLApi.Presentation.Tests.Integration.Authentication;

using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using GraphQL.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Shouldly;
using Xunit;

public class AuthenticationTests : IDisposable
{
    private const string Authority = "https://login.example.com";
    private const string Audience = "https://api.example.com";

    private static readonly SymmetricSecurityKey SigningKey = new(Encoding.UTF8.GetBytes("a-test-signing-key-that-is-long-enough-for-hs256"));

    private readonly GraphQLApplication application = new(
        settings: new Dictionary<string, string?>
        {
            ["Authentication:Authority"] = Authority,
            ["Authentication:Audience"] = Audience
        },
        configureServices: services => services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            options.Configuration = new OpenIdConnectConfiguration { Issuer = Authority };
            options.TokenValidationParameters.IssuerSigningKey = SigningKey;
            options.TokenValidationParameters.ValidIssuer = Authority;
        }));

    [Theory]
    [InlineData("{movies{nodes{id}}}")]
    [InlineData("{authors{nodes{id}}}")]
    [InlineData("{reviews{nodes{id}}}")]
    [InlineData("{version{fileVersion}}")]
    public async Task Query_WithoutToken_ShouldReturn_NotAuthenticated(string query)
    {
        // Arrange
        using var client = this.application.CreateClient();

        // Act
        var result = await Send(client, query);

        // Assert
        new object?[] { result.Data?.Movies, result.Data?.Authors, result.Data?.Reviews, result.Data?.Version }.ShouldAllBe(field => field == null);
        result.Errors.ShouldNotBeEmpty();
        result.Errors[0].Extensions.Code.ShouldBe("AUTH_NOT_AUTHENTICATED");
    }

    [Fact]
    public async Task Mutation_WithoutToken_ShouldReturn_NotAuthenticated()
    {
        // Arrange
        using var client = this.application.CreateClient();

        // Act
        var result = await Send(client, $"mutation{{deleteReview(input:{{id:\"{Guid.NewGuid()}\"}}){{reviewId}}}}");

        // Assert
        result.Errors.ShouldNotBeEmpty();
        result.Errors[0].Extensions.Code.ShouldBe("AUTH_NOT_AUTHENTICATED");
    }

    [Theory]
    [InlineData("createReview(input:{authorId:\"b7a2c8f0-5d41-4a53-9e0b-3c1f6d2e8a47\",movieId:\"b7a2c8f0-5d41-4a53-9e0b-3c1f6d2e8a47\",stars:5}){review{id}}")]
    [InlineData("updateReview(input:{id:\"b7a2c8f0-5d41-4a53-9e0b-3c1f6d2e8a47\",stars:4}){review{id}}")]
    [InlineData("deleteReview(input:{id:\"b7a2c8f0-5d41-4a53-9e0b-3c1f6d2e8a47\"}){reviewId}")]
    public async Task Mutation_WithoutWriteScope_ShouldReturn_NotAuthorized(string mutation)
    {
        // Arrange
        using var client = this.application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(Audience));

        // Act
        var result = await Send(client, $"mutation{{{mutation}}}");

        // Assert
        result.Errors.ShouldNotBeEmpty();
        result.Errors[0].Extensions.Code.ShouldBe("AUTH_NOT_AUTHORIZED");
    }

    [Fact]
    public async Task DeleteReview_WithAnotherScope_ShouldReturn_NotAuthorized()
    {
        // Arrange
        using var client = this.application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(Audience, new Claim("scope", "reviews.read")));
        var reviewId = await GetFirstIdAsync(client, "reviews");

        // Act
        var result = await Send(client, $"mutation{{deleteReview(input:{{id:\"{reviewId}\"}}){{reviewId}}}}");

        // Assert
        result.Errors.ShouldNotBeEmpty();
        result.Errors[0].Extensions.Code.ShouldBe("AUTH_NOT_AUTHORIZED");
    }

    [Theory]
    [InlineData("scope", "reviews.write")]
    [InlineData("scope", "openid reviews.write")]
    [InlineData("scp", "reviews.write")]
    public async Task DeleteReview_WithWriteScope_ShouldReturn_ReviewId(string claim, string value)
    {
        // Arrange
        using var client = this.application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(Audience, new Claim(claim, value)));
        var reviewId = await GetFirstIdAsync(client, "reviews");

        // Act
        using var result = await SendRaw(client, $"mutation{{deleteReview(input:{{id:\"{reviewId}\"}}){{reviewId}}}}");

        // Assert
        result.RootElement.TryGetProperty("errors", out _).ShouldBeFalse();
        result.RootElement.GetProperty("data").GetProperty("deleteReview").GetProperty("reviewId").GetGuid().ShouldBe(reviewId);
    }

    [Fact]
    public async Task CreateReview_WithWriteScope_ShouldReturn_Review()
    {
        // Arrange
        using var client = this.application.CreateClient();

        // Two scope claims, which the token carries as an array, the way dotnet user-jwts writes them.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(Audience, new Claim("scope", "openid"), new Claim("scope", "reviews.write")));
        var authorId = await GetFirstIdAsync(client, "authors");
        var movieId = await GetFirstIdAsync(client, "movies");

        // Act
        using var result = await SendRaw(client, $"mutation{{createReview(input:{{authorId:\"{authorId}\",movieId:\"{movieId}\",stars:5}}){{review{{id}}}}}}");

        // Assert
        result.RootElement.TryGetProperty("errors", out _).ShouldBeFalse();
        result.RootElement.GetProperty("data").GetProperty("createReview").GetProperty("review").GetProperty("id").GetGuid().ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public async Task UpdateReview_WithWriteScope_ShouldReturn_Review()
    {
        // Arrange
        using var client = this.application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(Audience, new Claim("scope", "reviews.write")));
        var reviewId = await GetFirstIdAsync(client, "reviews");

        // Act
        using var result = await SendRaw(client, $"mutation{{updateReview(input:{{id:\"{reviewId}\",stars:4}}){{review{{id}}}}}}");

        // Assert
        result.RootElement.TryGetProperty("errors", out _).ShouldBeFalse();
        result.RootElement.GetProperty("data").GetProperty("updateReview").GetProperty("review").GetProperty("id").GetGuid().ShouldBe(reviewId);
    }

    [Fact]
    public async Task Query_WithWrongAudience_ShouldReturn_NotAuthenticated()
    {
        // Arrange
        using var client = this.application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken("https://someone-else.example.com"));

        // Act
        var result = await Send(client, "{movies{nodes{id}}}");

        // Assert
        result.Errors.ShouldNotBeEmpty();
        result.Errors[0].Extensions.Code.ShouldBe("AUTH_NOT_AUTHENTICATED");
    }

    [Fact]
    public async Task Query_WithToken_ShouldReturn_Data()
    {
        // Arrange
        using var client = this.application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(Audience));

        // Act
        var result = await Send(client, "{movies{nodes{id}}}");

        // Assert
        result.Errors.ShouldBeNull();
        result.Data.Movies.Nodes.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task Version_WithToken_ShouldReturn_Version()
    {
        // Arrange
        using var client = this.application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(Audience));

        // Act
        var result = await Send(client, "{version{fileVersion}}");

        // Assert
        result.Errors.ShouldBeNull();
        result.Data.Version.FileVersion.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Introspection_WithoutToken_ShouldReturn_Error()
    {
        // Arrange
        using var client = this.application.CreateClient();

        // Act
        using var result = await SendRaw(client, "{__schema{queryType{name}}}");

        // Assert
        result.RootElement.TryGetProperty("errors", out var errors).ShouldBeTrue();
        errors.GetArrayLength().ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Introspection_WithToken_ShouldReturn_Schema()
    {
        // Arrange
        using var client = this.application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(Audience));

        // Act
        using var result = await SendRaw(client, "{__schema{queryType{name}}}");

        // Assert
        result.RootElement.TryGetProperty("errors", out _).ShouldBeFalse();
        result.RootElement.GetProperty("data").GetProperty("__schema").GetProperty("queryType").GetProperty("name").GetString().ShouldBe("Query");
    }

    [Fact]
    public async Task SchemaDownload_WithoutToken_ShouldNotReturn_Schema()
    {
        // Arrange
        using var client = this.application.CreateClient();

        // Act
        using var response = await client.GetAsync("/graphql?sdl");

        // Assert
        (await response.Content.ReadAsStringAsync()).ShouldNotContain("type Query");
    }

    public void Dispose()
    {
        this.application.Dispose();
        GC.SuppressFinalize(this);
    }

    private static async Task<GraphData> Send(HttpClient client, string query)
    {
        using var response = await client.PostAsync("/graphql", new { query }.ToStringContent());

        return (await response.Content.ReadAsStringAsync()).Deserialize<GraphData>();
    }

    private static async Task<JsonDocument> SendRaw(HttpClient client, string query)
    {
        using var response = await client.PostAsync("/graphql", new { query }.ToStringContent());

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static async Task<Guid> GetFirstIdAsync(HttpClient client, string field)
    {
        using var result = await SendRaw(client, $"{{{field}{{nodes{{id}}}}}}");

        return result.RootElement.GetProperty("data").GetProperty(field).GetProperty("nodes")[0].GetProperty("id").GetGuid();
    }

    private static string CreateToken(string audience, params Claim[] scopes)
    {
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Authority,
            Audience = audience,
            Subject = new ClaimsIdentity([new Claim("sub", "test-user"), .. scopes]),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256)
        });
    }
}
