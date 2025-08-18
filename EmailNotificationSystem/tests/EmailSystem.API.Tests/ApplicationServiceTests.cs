using EmailSystem.API.Services;
using EmailSystem.API.DTOs;
using EmailSystem.Data;
using EmailSystem.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace EmailSystem.API.Tests;

public class ApplicationServiceTests : IDisposable
{
    private readonly EmailDbContext _context;
    private readonly ApplicationService _service;
    private readonly Mock<ILogger<ApplicationService>> _loggerMock;

    public ApplicationServiceTests()
    {
        var options = new DbContextOptionsBuilder<EmailDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new EmailDbContext(options);
        _loggerMock = new Mock<ILogger<ApplicationService>>();
        _service = new ApplicationService(_context, _loggerMock.Object);
    }

    [Fact]
    public async Task CreateApplicationAsync_ShouldCreateApplicationAndEmail()
    {
        // Arrange
        var request = new ApplicationRequestDto
        {
            ApplicantName = "John Doe",
            ApplicantEmail = "john@example.com",
            ApplicationType = "Loan"
        };

        // Act
        var result = await _service.CreateApplicationAsync(request);

        // Assert
        Assert.NotEqual(Guid.Empty, result.ApplicationId);
        Assert.Equal("Submitted", result.Status);

        var application = await _context.Applications.FindAsync(result.ApplicationId);
        Assert.NotNull(application);
        Assert.Equal(request.ApplicantName, application.ApplicantName);

        var email = await _context.Emails.FirstOrDefaultAsync(e => e.ApplicationId == result.ApplicationId);
        Assert.NotNull(email);
        Assert.Equal("loan-confirmation", email.TemplateId);
        Assert.Equal(EmailStatus.Initiated, email.Status);

        var auditLog = await _context.EmailAuditLogs.FirstOrDefaultAsync(a => a.EmailId == email.Id);
        Assert.NotNull(auditLog);
        Assert.Equal(EmailStatus.Initiated, auditLog.Status);

        var outboxEntry = await _context.EmailOutboxes.FirstOrDefaultAsync(o => o.EmailId == email.Id);
        Assert.NotNull(outboxEntry);
        Assert.Equal("EmailRequested", outboxEntry.EventType);
        Assert.False(outboxEntry.IsProcessed);
    }

    [Theory]
    [InlineData("loan", "loan-confirmation")]
    [InlineData("account", "account-confirmation")]
    [InlineData("card", "card-confirmation")]
    [InlineData("other", "general-confirmation")]
    public async Task CreateApplicationAsync_ShouldSelectCorrectTemplate(string applicationType, string expectedTemplateId)
    {
        // Arrange
        var request = new ApplicationRequestDto
        {
            ApplicantName = "Test User",
            ApplicantEmail = "test@example.com",
            ApplicationType = applicationType
        };

        // Act
        var result = await _service.CreateApplicationAsync(request);

        // Assert
        var email = await _context.Emails.FirstOrDefaultAsync(e => e.ApplicationId == result.ApplicationId);
        Assert.NotNull(email);
        Assert.Equal(expectedTemplateId, email.TemplateId);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
