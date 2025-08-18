using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using EmailSystem.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using EmailSystem.API.DTOs;
using System.Text;
using Xunit;

namespace EmailSystem.API.Tests;

public class IntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public IntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<EmailDbContext>));

                if (descriptor != null)
                    services.Remove(descriptor);

                services.AddDbContext<EmailDbContext>(options =>
                    options.UseInMemoryDatabase("InMemoryDbForTesting"));
            });
        });

        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task SubmitApplication_ShouldReturnAccepted()
    {
        // Arrange
        var request = new ApplicationRequestDto
        {
            ApplicantName = "Integration Test User",
            ApplicantEmail = "integration@example.com",
            ApplicationType = "Loan"
        };

        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PostAsync("/api/applications", content);

        // Assert
        Assert.Equal(System.Net.HttpStatusCode.Accepted, response.StatusCode);

        var responseContent = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ApplicationResponseDto>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.ApplicationId);
        Assert.Equal("Submitted", result.Status);
    }

    [Fact]
    public async Task GetEmailAudit_ShouldReturnAuditLogs()
    {
        // Act
        var response = await _client.GetAsync("/api/applications/emails/audit");

        // Assert
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);

        var responseContent = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<IEnumerable<EmailAuditResponseDto>>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.NotNull(result);
    }
}
