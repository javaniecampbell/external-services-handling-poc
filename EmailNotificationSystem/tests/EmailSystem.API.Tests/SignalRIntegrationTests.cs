using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using EmailSystem.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;
using System.Threading.Tasks;

namespace EmailSystem.API.Tests;

public class SignalRIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public SignalRIntegrationTests(WebApplicationFactory<Program> factory)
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
                    options.UseInMemoryDatabase("InMemoryDbForSignalRTesting"));
            });
        });
    }

    [Fact]
    public async Task SignalRHub_ShouldConnectSuccessfully()
    {
        // Arrange
        var client = _factory.CreateClient();
        var hubUrl = _factory.Server.BaseAddress + "emailHub";
        
        var connection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            })
            .Build();

        // Act
        await connection.StartAsync();

        // Assert
        Assert.Equal(HubConnectionState.Connected, connection.State);

        // Cleanup
        await connection.DisposeAsync();
    }

    [Fact]
    public async Task SignalRHub_ShouldJoinApplicationGroup()
    {
        // Arrange
        var client = _factory.CreateClient();
        var hubUrl = _factory.Server.BaseAddress + "emailHub";
        
        var connection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            })
            .Build();

        await connection.StartAsync();

        // Act & Assert
        var joinTask = connection.InvokeAsync("JoinApplicationGroup", "test-app-id");
        await joinTask;

        // Should complete without throwing
        Assert.True(joinTask.IsCompletedSuccessfully);

        // Cleanup
        await connection.DisposeAsync();
    }

    [Fact]
    public async Task SignalRHub_ShouldJoinAdminGroup()
    {
        // Arrange
        var client = _factory.CreateClient();
        var hubUrl = _factory.Server.BaseAddress + "emailHub";
        
        var connection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options =>
            {
                options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            })
            .Build();

        await connection.StartAsync();

        // Act & Assert
        var joinTask = connection.InvokeAsync("JoinAdminGroup");
        await joinTask;

        // Should complete without throwing
        Assert.True(joinTask.IsCompletedSuccessfully);

        // Cleanup
        await connection.DisposeAsync();
    }
}
