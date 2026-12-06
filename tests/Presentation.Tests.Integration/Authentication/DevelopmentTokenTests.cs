namespace CleanGraphQLApi.Presentation.Tests.Integration.Authentication;

using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shouldly;
using Xunit;

public class DevelopmentTokenTests : IDisposable
{
    private const string Issuer = "dotnet-user-jwts";
    private const string Audience = "http://localhost";

    private static readonly byte[] KeyBytes = Encoding.UTF8.GetBytes("a-development-signing-key-for-the-tests-1234");

    // What dotnet user-jwts writes: the issuer and audiences in appsettings.Development.json, the key in user secrets.
    private readonly GraphQLApplication application = new(settings: new Dictionary<string, string?>
    {
        ["Authentication:Schemes:Bearer:ValidIssuer"] = Issuer,
        ["Authentication:Schemes:Bearer:ValidAudiences:0"] = Audience,
        ["Authentication:Schemes:Bearer:SigningKeys:0:Id"] = "test",
        ["Authentication:Schemes:Bearer:SigningKeys:0:Issuer"] = Issuer,
        ["Authentication:Schemes:Bearer:SigningKeys:0:Value"] = Convert.ToBase64String(KeyBytes),
        ["Authentication:Schemes:Bearer:SigningKeys:0:Length"] = "32"
    });

    [Fact]
    public async Task Query_WithoutToken_ShouldReturn_NotAuthenticated()
    {
        // Arrange
        using var client = this.application.CreateClient();

        // Act
        using var result = await Send(client);

        // Assert
        result.RootElement.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString().ShouldBe("AUTH_NOT_AUTHENTICATED");
    }

    [Fact]
    public async Task Query_WithDevelopmentToken_ShouldReturn_Data()
    {
        // Arrange
        using var client = this.application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(KeyBytes));

        // Act
        using var result = await Send(client);

        // Assert
        result.RootElement.TryGetProperty("errors", out _).ShouldBeFalse();
        result.RootElement.GetProperty("data").GetProperty("version").GetProperty("fileVersion").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    private static async Task<JsonDocument> Send(HttpClient client)
    {
        using var response = await client.PostAsync("/graphql", new { query = "{version{fileVersion}}" }.ToStringContent());

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.application.Dispose();
        }
    }

    private static string CreateToken(byte[] key)
    {
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity([new Claim("sub", "developer")]),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)
        });
    }
}
