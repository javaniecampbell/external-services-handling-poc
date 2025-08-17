//============================================================================
// SOLUTION STRUCTURE
//============================================================================
/*
EmailNotificationSystem/
├── src/
│   ├── SharedServices.Email/           # NuGet Package
│   ├── EmailSystem.API/               # Main API
│   ├── EmailSystem.Functions/         # Azure Durable Functions
│   └── EmailSystem.Data/              # Data Layer
├── tests/
│   ├── EmailSystem.API.Tests/
│   └── EmailSystem.Functions.Tests/
└── docker-compose.yml
*/

//============================================================================
// 1. SharedServices.Email (NuGet Package)
//============================================================================

// SharedServices.Email/SharedServices.Email.csproj
/*
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <PackageId>SharedServices.Email</PackageId>
    <Version>1.0.0</Version>
    <Authors>EmailSystem</Authors>
    <Description>Shared email services and abstractions</Description>
  </PropertyGroup>
  
  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.DependencyInjection.Abstractions" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Logging.Abstractions" Version="8.0.0" />
  </ItemGroup>
</Project>
*/

// SharedServices.Email/Models/EmailRequest.cs
namespace SharedServices.Email.Models;

public class EmailRequest
{
    public string TemplateId { get; set; } = string.Empty;
    public string[] Recipients { get; set; } = Array.Empty<string>();
    public Dictionary<string, object> Tokens { get; set; } = new();
    public string Subject { get; set; } = string.Empty;
    public int Priority { get; set; } = 1;
}

public class EmailResponse
{
    public bool Success { get; set; }
    public string? MessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime SentAt { get; set; }
}

// SharedServices.Email/Abstractions/IEmailSender.cs
namespace SharedServices.Email.Abstractions;

public interface IEmailSender
{
    Task<EmailResponse> SendAsync(EmailRequest request, CancellationToken cancellationToken = default);
    Task<IEnumerable<EmailResponse>> SendManyAsync(IEnumerable<EmailRequest> requests, CancellationToken cancellationToken = default);
}

// SharedServices.Email/Abstractions/IEventPublisher.cs
namespace SharedServices.Email.Abstractions;

public interface IEventPublisher
{
    Task PublishAsync<T>(T eventData, string eventType, CancellationToken cancellationToken = default) where T : class;
    Task PublishManyAsync<T>(IEnumerable<T> events, string eventType, CancellationToken cancellationToken = default) where T : class;
}

// SharedServices.Email/Events/EmailEvent.cs
namespace SharedServices.Email.Events;

public class EmailEvent
{
    public Guid EmailId { get; set; }
    public string TemplateId { get; set; } = string.Empty;
    public string[] Recipients { get; set; } = Array.Empty<string>();
    public Dictionary<string, object> Tokens { get; set; } = new();
    public string Subject { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

//============================================================================
// 2. EmailSystem.Data (Data Layer)
//============================================================================

// EmailSystem.Data/EmailSystem.Data.csproj
/*
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>
  
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="8.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="8.0.0" />
  </ItemGroup>
  
  <ItemGroup>
    <ProjectReference Include="../SharedServices.Email/SharedServices.Email.csproj" />
  </ItemGroup>
</Project>
*/

// EmailSystem.Data/Models/Application.cs
namespace EmailSystem.Data.Models;

public class Application
{
    public Guid Id { get; set; }
    public string ApplicantName { get; set; } = string.Empty;
    public string ApplicantEmail { get; set; } = string.Empty;
    public string ApplicationType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    public virtual ICollection<Email> Emails { get; set; } = new List<Email>();
}

// EmailSystem.Data/Models/Email.cs
namespace EmailSystem.Data.Models;

public class Email
{
    public Guid Id { get; set; }
    public string TemplateId { get; set; } = string.Empty;
    public string TemplateVersion { get; set; } = "1.0";
    public string Subject { get; set; } = string.Empty;
    public string TokensJson { get; set; } = "{}";
    public string Recipients { get; set; } = string.Empty; // JSON array
    public EmailStatus Status { get; set; } = EmailStatus.Initiated;
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Foreign key
    public Guid? ApplicationId { get; set; }
    public virtual Application? Application { get; set; }
    
    public virtual ICollection<EmailAuditLog> AuditLogs { get; set; } = new List<EmailAuditLog>();
}

public enum EmailStatus
{
    Initiated = 0,
    Created = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4
}

// EmailSystem.Data/Models/EmailAuditLog.cs
namespace EmailSystem.Data.Models;

public class EmailAuditLog
{
    public Guid Id { get; set; }
    public Guid EmailId { get; set; }
    public EmailStatus Status { get; set; }
    public string? Details { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public virtual Email Email { get; set; } = null!;
}

// EmailSystem.Data/Models/EmailOutbox.cs
namespace EmailSystem.Data.Models;

public class EmailOutbox
{
    public Guid Id { get; set; }
    public Guid EmailId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public bool IsProcessed { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    
    public virtual Email Email { get; set; } = null!;
}

// EmailSystem.Data/EmailDbContext.cs
using Microsoft.EntityFrameworkCore;
using EmailSystem.Data.Models;

namespace EmailSystem.Data;

public class EmailDbContext : DbContext
{
    public EmailDbContext(DbContextOptions<EmailDbContext> options) : base(options) { }

    public DbSet<Application> Applications { get; set; }
    public DbSet<Email> Emails { get; set; }
    public DbSet<EmailAuditLog> EmailAuditLogs { get; set; }
    public DbSet<EmailOutbox> EmailOutboxes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Application>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ApplicantName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.ApplicantEmail).IsRequired().HasMaxLength(300);
            entity.Property(e => e.ApplicationType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
        });

        modelBuilder.Entity<Email>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TemplateId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(500);
            entity.Property(e => e.TokensJson).IsRequired();
            entity.Property(e => e.Recipients).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            
            entity.HasOne(e => e.Application)
                  .WithMany(a => a.Emails)
                  .HasForeignKey(e => e.ApplicationId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EmailAuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status).IsRequired();
            
            entity.HasOne(e => e.Email)
                  .WithMany(email => email.AuditLogs)
                  .HasForeignKey(e => e.EmailId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EmailOutbox>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Payload).IsRequired();
            
            entity.HasOne(e => e.Email)
                  .WithMany()
                  .HasForeignKey(e => e.EmailId)
                  .OnDelete(DeleteBehavior.Cascade);
                  
            entity.HasIndex(e => new { e.IsProcessed, e.CreatedAt });
        });
    }
}

//============================================================================
// 3. EmailSystem.API (Main API Project)
//============================================================================

// EmailSystem.API/EmailSystem.API.csproj
/*
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="8.0.0" />
    <PackageReference Include="Azure.Messaging.ServiceBus" Version="7.17.0" />
    <PackageReference Include="Swashbuckle.AspNetCore" Version="6.5.0" />
    <PackageReference Include="Serilog.AspNetCore" Version="8.0.0" />
    <PackageReference Include="Serilog.Sinks.Console" Version="5.0.0" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="../EmailSystem.Data/EmailSystem.Data.csproj" />
    <ProjectReference Include="../SharedServices.Email/SharedServices.Email.csproj" />
  </ItemGroup>
</Project>
*/

// EmailSystem.API/DTOs/ApplicationRequestDto.cs
namespace EmailSystem.API.DTOs;

public class ApplicationRequestDto
{
    public string ApplicantName { get; set; } = string.Empty;
    public string ApplicantEmail { get; set; } = string.Empty;
    public string ApplicationType { get; set; } = string.Empty;
    public Dictionary<string, object> AdditionalData { get; set; } = new();
}

public class ApplicationResponseDto
{
    public Guid ApplicationId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class EmailAuditResponseDto
{
    public Guid EmailId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}

// EmailSystem.API/Services/EventPublisherService.cs
using Azure.Messaging.ServiceBus;
using SharedServices.Email.Abstractions;
using System.Text.Json;

namespace EmailSystem.API.Services;

public class EventPublisherService : IEventPublisher, IDisposable
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _sender;
    private readonly ILogger<EventPublisherService> _logger;

    public EventPublisherService(ServiceBusClient client, IConfiguration configuration, ILogger<EventPublisherService> logger)
    {
        _client = client;
        _logger = logger;
        var queueName = configuration.GetConnectionString("EmailQueueName") ?? "email-queue";
        _sender = _client.CreateSender(queueName);
    }

    public async Task PublishAsync<T>(T eventData, string eventType, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            var json = JsonSerializer.Serialize(eventData);
            var message = new ServiceBusMessage(json)
            {
                Subject = eventType,
                ContentType = "application/json"
            };

            await _sender.SendMessageAsync(message, cancellationToken);
            _logger.LogInformation("Published event {EventType} to service bus", eventType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventType}", eventType);
            throw;
        }
    }

    public async Task PublishManyAsync<T>(IEnumerable<T> events, string eventType, CancellationToken cancellationToken = default) where T : class
    {
        var messages = events.Select(eventData =>
        {
            var json = JsonSerializer.Serialize(eventData);
            return new ServiceBusMessage(json)
            {
                Subject = eventType,
                ContentType = "application/json"
            };
        }).ToList();

        if (messages.Any())
        {
            await _sender.SendMessagesAsync(messages, cancellationToken);
            _logger.LogInformation("Published {Count} events of type {EventType} to service bus", messages.Count, eventType);
        }
    }

    public void Dispose()
    {
        _sender?.DisposeAsync().AsTask().Wait();
        _client?.DisposeAsync().AsTask().Wait();
    }
}

// EmailSystem.API/Services/ApplicationService.cs
using EmailSystem.Data;
using EmailSystem.Data.Models;
using EmailSystem.API.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using SharedServices.Email.Events;

namespace EmailSystem.API.Services;

public class ApplicationService
{
    private readonly EmailDbContext _context;
    private readonly ILogger<ApplicationService> _logger;

    public ApplicationService(EmailDbContext context, ILogger<ApplicationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ApplicationResponseDto> CreateApplicationAsync(ApplicationRequestDto request, CancellationToken cancellationToken = default)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        
        try
        {
            // Create application
            var application = new Application
            {
                Id = Guid.NewGuid(),
                ApplicantName = request.ApplicantName,
                ApplicantEmail = request.ApplicantEmail,
                ApplicationType = request.ApplicationType,
                Status = "Submitted"
            };

            _context.Applications.Add(application);

            // Create email record
            var email = new Email
            {
                Id = Guid.NewGuid(),
                TemplateId = GetTemplateId(request.ApplicationType),
                Subject = $"Application Confirmation - {request.ApplicationType}",
                Recipients = JsonSerializer.Serialize(new[] { request.ApplicantEmail }),
                TokensJson = JsonSerializer.Serialize(new Dictionary<string, object>
                {
                    ["ApplicantName"] = request.ApplicantName,
                    ["ApplicationType"] = request.ApplicationType,
                    ["ApplicationId"] = application.Id,
                    ["AdditionalData"] = request.AdditionalData
                }),
                ApplicationId = application.Id,
                Status = EmailStatus.Initiated
            };

            _context.Emails.Add(email);

            // Create audit log
            var auditLog = new EmailAuditLog
            {
                Id = Guid.NewGuid(),
                EmailId = email.Id,
                Status = EmailStatus.Initiated,
                Details = "Email request created for application submission"
            };

            _context.EmailAuditLogs.Add(auditLog);

            // Create outbox entry
            var emailEvent = new EmailEvent
            {
                EmailId = email.Id,
                TemplateId = email.TemplateId,
                Recipients = new[] { request.ApplicantEmail },
                Tokens = JsonSerializer.Deserialize<Dictionary<string, object>>(email.TokensJson) ?? new(),
                Subject = email.Subject
            };

            var outboxEntry = new EmailOutbox
            {
                Id = Guid.NewGuid(),
                EmailId = email.Id,
                EventType = "EmailRequested",
                Payload = JsonSerializer.Serialize(emailEvent)
            };

            _context.EmailOutboxes.Add(outboxEntry);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation("Application {ApplicationId} created successfully", application.Id);

            return new ApplicationResponseDto
            {
                ApplicationId = application.Id,
                Status = application.Status,
                CreatedAt = application.CreatedAt
            };
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Failed to create application");
            throw;
        }
    }

    public async Task<IEnumerable<EmailAuditResponseDto>> GetEmailAuditAsync(Guid? applicationId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.EmailAuditLogs
            .Include(log => log.Email)
            .AsQueryable();

        if (applicationId.HasValue)
        {
            query = query.Where(log => log.Email.ApplicationId == applicationId);
        }

        var auditLogs = await query
            .OrderByDescending(log => log.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        return auditLogs.Select(log => new EmailAuditResponseDto
        {
            EmailId = log.EmailId,
            Status = log.Status.ToString(),
            Details = log.Details,
            CreatedAt = log.CreatedAt
        });
    }

    private static string GetTemplateId(string applicationType)
    {
        return applicationType.ToLower() switch
        {
            "loan" => "loan-confirmation",
            "account" => "account-confirmation",
            "card" => "card-confirmation",
            _ => "general-confirmation"
        };
    }
}

// EmailSystem.API/Services/OutboxProcessorService.cs
using EmailSystem.Data;
using EmailSystem.Data.Models;
using SharedServices.Email.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace EmailSystem.API.Services;

public class OutboxProcessorService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OutboxProcessorService> _logger;
    private readonly TimeSpan _pollingInterval = TimeSpan.FromSeconds(30);

    public OutboxProcessorService(IServiceProvider serviceProvider, ILogger<OutboxProcessorService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Outbox processor service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOutboxMessages(stoppingToken);
                await Task.Delay(_pollingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing outbox messages");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }

        _logger.LogInformation("Outbox processor service stopped");
    }

    private async Task ProcessOutboxMessages(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<EmailDbContext>();
        var eventPublisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

        var pendingMessages = await context.EmailOutboxes
            .Where(msg => !msg.IsProcessed)
            .OrderBy(msg => msg.CreatedAt)
            .Take(10)
            .ToListAsync(cancellationToken);

        if (!pendingMessages.Any())
            return;

        _logger.LogInformation("Processing {Count} outbox messages", pendingMessages.Count);

        foreach (var message in pendingMessages)
        {
            try
            {
                // Update email status to Created
                var email = await context.Emails.FindAsync(message.EmailId);
                if (email != null && email.Status == EmailStatus.Initiated)
                {
                    email.Status = EmailStatus.Created;
                    email.UpdatedAt = DateTime.UtcNow;

                    // Add audit log
                    var auditLog = new EmailAuditLog
                    {
                        Id = Guid.NewGuid(),
                        EmailId = email.Id,
                        Status = EmailStatus.Created,
                        Details = "Email moved to processing queue"
                    };
                    context.EmailAuditLogs.Add(auditLog);
                }

                // Publish to service bus
                await eventPublisher.PublishAsync(message.Payload, message.EventType, cancellationToken);

                // Mark as processed
                message.IsProcessed = true;
                message.ProcessedAt = DateTime.UtcNow;

                await context.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Processed outbox message {MessageId}", message.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process outbox message {MessageId}", message.Id);
            }
        }
    }
}

// EmailSystem.API/Controllers/ApplicationsController.cs
using Microsoft.AspNetCore.Mvc;
using EmailSystem.API.Services;
using EmailSystem.API.DTOs;

namespace EmailSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApplicationsController : ControllerBase
{
    private readonly ApplicationService _applicationService;

    public ApplicationsController(ApplicationService applicationService)
    {
        _applicationService = applicationService;
    }

    [HttpPost]
    public async Task<ActionResult<ApplicationResponseDto>> SubmitApplication(
        [FromBody] ApplicationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var result = await _applicationService.CreateApplicationAsync(request, cancellationToken);
        return Accepted(result);
    }

    [HttpGet("emails/audit")]
    public async Task<ActionResult<IEnumerable<EmailAuditResponseDto>>> GetEmailAudit(
        [FromQuery] Guid? applicationId = null,
        CancellationToken cancellationToken = default)
    {
        var auditLogs = await _applicationService.GetEmailAuditAsync(applicationId, cancellationToken);
        return Ok(auditLogs);
    }
}

// EmailSystem.API/Program.cs
using EmailSystem.API.Services;
using EmailSystem.Data;
using Microsoft.EntityFrameworkCore;
using Azure.Messaging.ServiceBus;
using SharedServices.Email.Abstractions;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Logging
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// Database
builder.Services.AddDbContext<EmailDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Azure Service Bus
builder.Services.AddSingleton(provider =>
{
    var connectionString = builder.Configuration.GetConnectionString("ServiceBus");
    return new ServiceBusClient(connectionString);
});

// Services
builder.Services.AddScoped<ApplicationService>();
builder.Services.AddScoped<IEventPublisher, EventPublisherService>();
builder.Services.AddHostedService<OutboxProcessorService>();

// Controllers
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<EmailDbContext>();
    await context.Database.EnsureCreatedAsync();
}

app.Run();

// EmailSystem.API/appsettings.json
/*
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=EmailSystemDb;Trusted_Connection=true;MultipleActiveResultSets=true",
    "ServiceBus": "Endpoint=sb://your-namespace.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your-key",
    "EmailQueueName": "email-queue"
  },
  "AllowedHosts": "*",
  "Serilog": {
    "Using": ["Serilog.Sinks.Console"],
    "MinimumLevel": "Information",
    "WriteTo": [
      {
        "Name": "Console"
      }
    ]
  }
}
*/

//============================================================================
// 4. EmailSystem.Functions (Azure Durable Functions)
//============================================================================

// EmailSystem.Functions/EmailSystem.Functions.csproj
/*
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <AzureFunctionsVersion>v4</AzureFunctionsVersion>
    <OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.Azure.Functions.Worker" Version="1.20.0" />
    <PackageReference Include="Microsoft.Azure.Functions.Worker.Sdk" Version="1.15.1" />
    <PackageReference Include="Microsoft.Azure.Functions.Worker.Extensions.DurableTask" Version="1.1.0" />
    <PackageReference Include="Microsoft.Azure.Functions.Worker.Extensions.ServiceBus" Version="5.16.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />
    <PackageReference Include="Microsoft.Extensions.Hosting" Version="8.0.0" />
    <PackageReference Include="SendGrid" Version="9.29.3" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="../EmailSystem.Data/EmailSystem.Data.csproj" />
    <ProjectReference Include="../SharedServices.Email/SharedServices.Email.csproj" />
  </ItemGroup>
  <ItemGroup>
    <None Update="host.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
    <None Update="local.settings.json">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
      <CopyToPublishDirectory>Never</CopyToPublishDirectory>
    </None>
  </ItemGroup>
</Project>
*/

// EmailSystem.Functions/Services/SendGridEmailSender.cs
using SendGrid;
using SendGrid.Helpers.Mail;
using SharedServices.Email.Abstractions;
using SharedServices.Email.Models;

namespace EmailSystem.Functions.Services;

public class SendGridEmailSender : IEmailSender
{
    private readonly ISendGridClient _sendGridClient;
    private readonly ILogger<SendGridEmailSender> _logger;

    public SendGridEmailSender(ISendGridClient sendGridClient, ILogger<SendGridEmailSender> logger)
    {
        _sendGridClient = sendGridClient;
        _logger = logger;
    }

    public async Task<EmailResponse> SendAsync(EmailRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var from = new EmailAddress("noreply@yourcompany.com", "Your Company");
            var subject = request.Subject;
            var to = new EmailAddress(request.Recipients.First());

            // Get template content (in real app, this would come from a template service)
            var htmlContent = await GetTemplateContentAsync(request.TemplateId, request.Tokens);

            var msg = MailHelper.CreateSingleEmail(from, to, subject, htmlContent, htmlContent);
            
            if (request.Recipients.Length > 1)
            {
                foreach (var recipient in request.Recipients.Skip(1))
                {
                    msg.AddTo(new EmailAddress(recipient));
                }
            }

            var response = await _sendGridClient.SendEmailAsync(msg, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Email sent successfully to {Recipients}", string.Join(", ", request.Recipients));
                return new EmailResponse
                {
                    Success = true,
                    MessageId = response.Headers.GetValues("X-Message-Id").FirstOrDefault(),
                    SentAt = DateTime.UtcNow
                };
            }
            else
            {
                var errorMessage = await response.Body.ReadAsStringAsync();
                _logger.LogError("Failed to send email. Status: {StatusCode}, Error: {Error}", response.StatusCode, errorMessage);
                return new EmailResponse
                {
                    Success = false,
                    ErrorMessage = $"SendGrid error: {response.StatusCode} - {errorMessage}"
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while sending email");
            return new EmailResponse
            {
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<IEnumerable<EmailResponse>> SendManyAsync(IEnumerable<EmailRequest> requests, CancellationToken cancellationToken = default)
    {
        var tasks = requests.Select(request => SendAsync(request, cancellationToken));
        return await Task.WhenAll(tasks);
    }

    private async Task<string> GetTemplateContentAsync(string templateId, Dictionary<string, object> tokens)
    {
        // In a real application, this would fetch from a template service or database
        var template = templateId switch
        {
            "loan-confirmation" => """
                <html>
                <body>
                    <h1>Loan Application Confirmation</h1>
                    <p>Dear {{ApplicantName}},</p>
                    <p>Thank you for submitting your loan application. Your application ID is: {{ApplicationId}}</p>
                    <p>We will review your application and contact you within 2-3 business days.</p>
                    <p>Best regards,<br/>The Loan Team</p>
                </body>
                </html>
                """,
            "account-confirmation" => """
                <html>
                <body>
                    <h1>Account Application Confirmation</h1>
                    <p>Dear {{ApplicantName}},</p>
                    <p>Thank you for applying for a new account. Your application ID is: {{ApplicationId}}</p>
                    <p>We will process your application and contact you within 1-2 business days.</p>
                    <p>Best regards,<br/>The Account Team</p>
                </body>
                </html>
                """,
            _ => """
                <html>
                <body>
                    <h1>Application Confirmation</h1>
                    <p>Dear {{ApplicantName}},</p>
                    <p>Thank you for your application. Your application ID is: {{ApplicationId}}</p>
                    <p>We will review your application and contact you soon.</p>
                    <p>Best regards,<br/>Customer Service</p>
                </body>
                </html>
                """
        };

        // Replace tokens
        foreach (var token in tokens)
        {
            template = template.Replace($"{{{{{token.Key}}}}}", token.Value?.ToString() ?? "");
        }

        return await Task.FromResult(template);
    }
}

// EmailSystem.Functions/EmailFunctions.cs
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;
using SharedServices.Email.Events;
using SharedServices.Email.Abstractions;
using EmailSystem.Data;
using EmailSystem.Data.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace EmailSystem.Functions;

public class EmailFunctions
{
    private readonly EmailDbContext _context;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<EmailFunctions> _logger;

    public EmailFunctions(EmailDbContext context, IEmailSender emailSender, ILogger<EmailFunctions> logger)
    {
        _context = context;
        _emailSender = emailSender;
        _logger = logger;
    }

    [Function("EmailProcessor")]
    public async Task<string> RunOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<string>();
        var emailEvent = JsonSerializer.Deserialize<EmailEvent>(input);

        if (emailEvent == null)
        {
            return "Invalid email event";
        }

        _logger.LogInformation("Processing email event for EmailId: {EmailId}", emailEvent.EmailId);

        try
        {
            // Update status to Processing
            await context.CallActivityAsync("UpdateEmailStatus", 
                new { EmailId = emailEvent.EmailId, Status = EmailStatus.Processing, Details = "Email processing started" });

            // Send email
            var result = await context.CallActivityAsync<bool>("SendEmail", emailEvent);

            if (result)
            {
                // Update status to Completed
                await context.CallActivityAsync("UpdateEmailStatus", 
                    new { EmailId = emailEvent.EmailId, Status = EmailStatus.Completed, Details = "Email sent successfully" });
                
                return "Email sent successfully";
            }
            else
            {
                // Update status to Failed
                await context.CallActivityAsync("UpdateEmailStatus", 
                    new { EmailId = emailEvent.EmailId, Status = EmailStatus.Failed, Details = "Email sending failed" });
                
                return "Email sending failed";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing email {EmailId}", emailEvent.EmailId);
            
            await context.CallActivityAsync("UpdateEmailStatus", 
                new { EmailId = emailEvent.EmailId, Status = EmailStatus.Failed, Details = $"Error: {ex.Message}" });
            
            return $"Error: {ex.Message}";
        }
    }

    [Function("EmailTrigger")]
    public async Task EmailTrigger(
        [ServiceBusTrigger("email-queue", Connection = "ServiceBusConnection")] string queueItem,
        [DurableClient] DurableTaskClient client)
    {
        _logger.LogInformation("Email trigger received: {QueueItem}", queueItem);

        var instanceId = Guid.NewGuid().ToString();
        await client.ScheduleNewOrchestrationInstanceAsync("EmailProcessor", queueItem, instanceId);
        
        _logger.LogInformation("Started orchestration with ID: {InstanceId}", instanceId);
    }

    [Function("SendEmail")]
    public async Task<bool> SendEmail([ActivityTrigger] EmailEvent emailEvent)
    {
        try
        {
            var request = new SharedServices.Email.Models.EmailRequest
            {
                TemplateId = emailEvent.TemplateId,
                Recipients = emailEvent.Recipients,
                Tokens = emailEvent.Tokens,
                Subject = emailEvent.Subject
            };

            var response = await _emailSender.SendAsync(request);
            return response.Success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email for EmailId: {EmailId}", emailEvent.EmailId);
            return false;
        }
    }

    [Function("UpdateEmailStatus")]
    public async Task UpdateEmailStatus([ActivityTrigger] dynamic input)
    {
        var emailId = Guid.Parse(input.EmailId.ToString());
        var status = Enum.Parse<EmailStatus>(input.Status.ToString());
        var details = input.Details?.ToString();

        var email = await _context.Emails.FindAsync(emailId);
        if (email != null)
        {
            email.Status = status;
            email.UpdatedAt = DateTime.UtcNow;

            var auditLog = new EmailAuditLog
            {
                Id = Guid.NewGuid(),
                EmailId = emailId,
                Status = status,
                Details = details
            };

            _context.EmailAuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Updated email {EmailId} status to {Status}", emailId, status);
        }
    }
}

// EmailSystem.Functions/Program.cs
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using EmailSystem.Data;
using Microsoft.EntityFrameworkCore;
using SendGrid.Extensions.DependencyInjection;
using SharedServices.Email.Abstractions;
using EmailSystem.Functions.Services;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices((context, services) =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        // Database
        services.AddDbContext<EmailDbContext>(options =>
            options.UseSqlServer(context.Configuration.GetConnectionString("DefaultConnection")));

        // SendGrid
        services.AddSendGrid(options =>
        {
            options.ApiKey = context.Configuration["SendGridApiKey"];
        });

        // Email service
        services.AddScoped<IEmailSender, SendGridEmailSender>();
    })
    .Build();

host.Run();

// EmailSystem.Functions/host.json
/*
{
  "version": "2.0",
  "logging": {
    "applicationInsights": {
      "samplingSettings": {
        "isEnabled": true,
        "excludedTypes": "Request"
      }
    }
  },
  "extensionBundle": {
    "id": "Microsoft.Azure.Functions.ExtensionBundle",
    "version": "[4.*, 5.0.0)"
  },
  "functionTimeout": "00:05:00"
}
*/

// EmailSystem.Functions/local.settings.json
/*
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "ServiceBusConnection": "Endpoint=sb://your-namespace.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=your-key",
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=EmailSystemDb;Trusted_Connection=true;MultipleActiveResultSets=true",
    "SendGridApiKey": "your-sendgrid-api-key"
  }
}
*/

//============================================================================
// 5. Test Projects
//============================================================================

// EmailSystem.API.Tests/EmailSystem.API.Tests.csproj
/*
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.8.0" />
    <PackageReference Include="xunit" Version="2.6.1" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.5.3" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="8.0.0" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="8.0.0" />
    <PackageReference Include="Moq" Version="4.20.69" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="../EmailSystem.API/EmailSystem.API.csproj" />
  </ItemGroup>
</Project>
*/

// EmailSystem.API.Tests/ApplicationServiceTests.cs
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

// EmailSystem.API.Tests/IntegrationTests.cs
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

//============================================================================
// 6. Docker Compose & Setup
//============================================================================

// docker-compose.yml
/*
version: '3.8'

services:
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      SA_PASSWORD: "YourStrong@Passw0rd"
      ACCEPT_EULA: "Y"
    ports:
      - "1433:1433"
    volumes:
      - sqlserver_data:/var/opt/mssql

  azurite:
    image: mcr.microsoft.com/azure-storage/azurite:latest
    ports:
      - "10000:10000"
      - "10001:10001"
      - "10002:10002"
    volumes:
      - azurite_data:/data
    command: "azurite --blobHost 0.0.0.0 --queueHost 0.0.0.0 --tableHost 0.0.0.0"

volumes:
  sqlserver_data:
  azurite_data:
*/

//============================================================================
// 7. Build and Run Instructions
//============================================================================

/*
SETUP INSTRUCTIONS:

1. Prerequisites:
   - .NET 8 SDK
   - Docker Desktop
   - Azure CLI (for deployment)
   - SendGrid account (for email sending)

2. Local Development Setup:

   # Start infrastructure
   docker-compose up -d

   # Build solution
   dotnet build

   # Run database migrations
   dotnet ef database update --project EmailSystem.API

   # Run API
   cd EmailSystem.API
   dotnet run

   # Run Functions (in another terminal)
   cd EmailSystem.Functions
   func start

3. Configuration:
   - Update connection strings in appsettings.json
   - Set SendGrid API key in local.settings.json
   - Configure Azure Service Bus connection string

4. Testing:
   # Run unit tests
   dotnet test

   # Test API endpoint
   curl -X POST https://localhost:7000/api/applications \
     -H "Content-Type: application/json" \
     -d '{
       "applicantName": "John Doe",
       "applicantEmail": "john@example.com",
       "applicationType": "Loan"
     }'

5. Deployment:
   - Deploy API to Azure App Service
   - Deploy Functions to Azure Functions
   - Configure Azure Service Bus
   - Set up Application Insights for monitoring

ARCHITECTURE SUMMARY:
- Frontend submits to Shared API
- API creates application and email records
- Outbox pattern ensures reliable messaging
- Background service processes outbox
- Azure Functions handle email sending
- Complete audit trail maintained
- Admin dashboard monitors via API
*/