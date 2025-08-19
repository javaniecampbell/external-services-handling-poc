# Email Notification System - Testing Guide

## 📋 Table of Contents
- [Overview](#overview)
- [Testing Strategy](#testing-strategy)
- [Test Categories](#test-categories)
- [Running Tests](#running-tests)
- [Unit Testing](#unit-testing)
- [Integration Testing](#integration-testing)
- [SignalR Testing](#signalr-testing)
- [End-to-End Testing](#end-to-end-testing)
- [Performance Testing](#performance-testing)
- [Test Data Management](#test-data-management)
- [Continuous Integration](#continuous-integration)
- [Testing Best Practices](#testing-best-practices)

## 🎯 Overview

The Email Notification System employs a comprehensive testing strategy that ensures reliability, performance, and maintainability across all components. Our testing pyramid includes unit tests, integration tests, and end-to-end tests.

### Testing Philosophy
- **Test-Driven Development (TDD)**: Write tests before implementation
- **Behavior-Driven Development (BDD)**: Tests describe system behavior
- **Fail Fast**: Quick feedback on broken functionality
- **Test Isolation**: Tests should not depend on each other
- **Deterministic**: Tests should produce consistent results

### Test Coverage Goals
- **Unit Tests**: 80%+ code coverage
- **Integration Tests**: All API endpoints
- **E2E Tests**: Critical user journeys
- **Performance Tests**: Load and stress scenarios

## 🏗️ Testing Strategy

### Testing Pyramid
```
                    /\
                   /  \
                  /E2E \     ← Few, slow, expensive
                 /Tests\
                /______\
               /        \
              /Integration\   ← Some, medium speed
             /   Tests    \
            /______________\
           /                \
          /   Unit Tests     \  ← Many, fast, cheap
         /____________________\
```

### Test Types Distribution
- **70%** Unit Tests - Fast, isolated, numerous
- **20%** Integration Tests - API and database integration
- **10%** E2E Tests - Critical user workflows

### Testing Environments
- **Local**: Developer workstation with Docker
- **CI**: GitHub Actions with test databases
- **Staging**: Production-like environment
- **Load Testing**: Dedicated performance environment

## 📊 Test Categories

### 1. Unit Tests
Test individual components in isolation.
```csharp
[Fact]
public async Task ApplicationService_CreateApplication_ShouldReturnValidResponse()
{
    // Arrange
    var service = new ApplicationService(mockContext, mockLogger);
    var request = new ApplicationRequestDto { /* test data */ };
    
    // Act
    var result = await service.CreateApplicationAsync(request);
    
    // Assert
    Assert.NotNull(result);
    Assert.NotEqual(Guid.Empty, result.ApplicationId);
}
```

### 2. Integration Tests
Test component interactions and external dependencies.
```csharp
[Fact]
public async Task POST_Applications_ShouldReturn202AndCreateDatabase()
{
    // Arrange
    var client = _factory.CreateClient();
    var request = new ApplicationRequestDto { /* test data */ };
    
    // Act
    var response = await client.PostAsJsonAsync("/api/applications", request);
    
    // Assert
    Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
    // Verify database state
}
```

### 3. SignalR Tests
Test real-time communication functionality.
```csharp
[Fact]
public async Task SignalR_ShouldBroadcastEmailStatusChange()
{
    // Arrange
    var connection = await CreateSignalRConnection();
    var received = new List<object>();
    connection.On<object>("EmailStatusChanged", data => received.Add(data));
    
    // Act
    await TriggerEmailStatusChange();
    
    // Assert
    await AssertSignalRMessageReceived(received, TimeSpan.FromSeconds(5));
}
```

### 4. Performance Tests
Test system performance under load.
```csharp
[Fact]
public async Task EmailProcessing_Under100ConcurrentRequests_ShouldMaintainPerformance()
{
    // Arrange
    var tasks = new List<Task>();
    var stopwatch = Stopwatch.StartNew();
    
    // Act
    for (int i = 0; i < 100; i++)
    {
        tasks.Add(SubmitApplicationAsync());
    }
    await Task.WhenAll(tasks);
    stopwatch.Stop();
    
    // Assert
    Assert.True(stopwatch.ElapsedMilliseconds < 5000);
}
```

## 🚀 Running Tests

### Local Development

#### Run All Tests
```bash
# .NET tests
dotnet test

# JavaScript tests (Frontend)
cd frontend && npm test

# JavaScript tests (Admin Dashboard)
cd admin-dashboard && npm test
```

#### Run Specific Test Categories
```bash
# Unit tests only
dotnet test --filter Category=Unit

# Integration tests only
dotnet test --filter Category=Integration

# SignalR tests only
dotnet test --filter Category=SignalR
```

#### Run with Coverage
```bash
# Install coverage tools
dotnet tool install --global coverlet.console
dotnet tool install --global dotnet-reportgenerator-globaltool

# Run tests with coverage
dotnet test --collect:"XPlat Code Coverage"

# Generate HTML report
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html
```

#### Run Performance Tests
```bash
# Run performance tests
dotnet test --filter Category=Performance

# Run with profiling
dotnet run --configuration Release --project tests/PerformanceTests
```

### Docker Testing Environment
```bash
# Start test environment
docker-compose -f docker-compose.test.yml up -d

# Run tests against containerized services
dotnet test --filter Category=Integration

# Cleanup
docker-compose -f docker-compose.test.yml down
```

### Database Setup for Testing
```bash
# Create test database
dotnet ef database update --connection "Server=(localdb)\\mssqllocaldb;Database=EmailSystemTestDb;Trusted_Connection=true"

# Reset test database
dotnet ef database drop --force --connection "Server=(localdb)\\mssqllocaldb;Database=EmailSystemTestDb;Trusted_Connection=true"
dotnet ef database update --connection "Server=(localdb)\\mssqllocaldb;Database=EmailSystemTestDb;Trusted_Connection=true"
```

## 🔧 Unit Testing

### Project Structure
```
tests/
├── EmailSystem.API.Tests/
│   ├── Controllers/
│   │   ├── ApplicationsControllerTests.cs
│   │   └── AdminControllerTests.cs
│   ├── Services/
│   │   ├── ApplicationServiceTests.cs
│   │   ├── EventPublisherServiceTests.cs
│   │   └── OutboxProcessorServiceTests.cs
│   └── Helpers/
│       └── TestDataFactory.cs
├── EmailSystem.Functions.Tests/
│   ├── EmailFunctionsTests.cs
│   ├── SendGridEmailSenderTests.cs
│   └── SignalRServiceTests.cs
└── SharedServices.Email.Tests/
    ├── EmailRequestTests.cs
    └── EmailEventTests.cs
```

### Unit Test Examples

#### Testing Application Service
```csharp
public class ApplicationServiceTests : IDisposable
{
    private readonly EmailDbContext _context;
    private readonly ApplicationService _service;
    private readonly Mock<INotificationService> _notificationMock;
    private readonly Mock<ILogger<ApplicationService>> _loggerMock;

    public ApplicationServiceTests()
    {
        var options = new DbContextOptionsBuilder<EmailDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new EmailDbContext(options);
        _notificationMock = new Mock<INotificationService>();
        _loggerMock = new Mock<ILogger<ApplicationService>>();
        _service = new ApplicationService(_context, _notificationMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task Should_Maintain_Response_Time_Under_Load()
    {
        // Arrange
        var request = TestDataFactory.CreateValidApplicationRequest();
        var responseTimes = new List<long>();

        // Act
        for (int i = 0; i < 50; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            var response = await Clients[0].PostAsJsonAsync("/api/applications", request);
            stopwatch.Stop();

            responseTimes.Add(stopwatch.ElapsedMilliseconds);
            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        }

        // Assert
        var averageResponseTime = responseTimes.Average();
        var maxResponseTime = responseTimes.Max();

        Assert.True(averageResponseTime < 500, $"Average response time too high: {averageResponseTime}ms");
        Assert.True(maxResponseTime < 1000, $"Max response time too high: {maxResponseTime}ms");
    }
}
```

### SignalR Performance Tests
```csharp
public class SignalRLoadTests
{
    [Fact]
    public async Task SignalR_Should_Handle_1000_Messages_Per_Minute()
    {
        // Arrange
        var connectionCount = 50;
        var messagesPerConnection = 20;
        var connections = new List<HubConnection>();
        var receivedMessages = new ConcurrentBag<string>();

        try
        {
            // Create connections
            for (int i = 0; i < connectionCount; i++)
            {
                var connection = new HubConnectionBuilder()
                    .WithUrl("http://localhost:5000/emailHub")
                    .Build();

                connection.On<string>("TestMessage", message => receivedMessages.Add(message));
                await connection.StartAsync();
                await connection.InvokeAsync("JoinAdminGroup");
                connections.Add(connection);
            }

            var stopwatch = Stopwatch.StartNew();

            // Act - Send messages
            var sendTasks = new List<Task>();
            for (int i = 0; i < messagesPerConnection; i++)
            {
                sendTasks.Add(TriggerTestNotification($"Message {i}"));
                await Task.Delay(50); // Spread out messages
            }

            await Task.WhenAll(sendTasks);
            await Task.Delay(5000); // Wait for message propagation
            stopwatch.Stop();

            // Assert
            var expectedMessages = connectionCount * messagesPerConnection;
            Assert.True(receivedMessages.Count >= expectedMessages * 0.95, // Allow 5% message loss
                $"Expected ~{expectedMessages} messages, received {receivedMessages.Count}");
            Assert.True(stopwatch.ElapsedMinutes < 2, "Test should complete within 2 minutes");
        }
        finally
        {
            foreach (var connection in connections)
            {
                await connection.DisposeAsync();
            }
        }
    }

    private async Task TriggerTestNotification(string message)
    {
        var client = new HttpClient();
        await client.PostAsJsonAsync("http://localhost:5000/api/monitoring/signalr/test-notification", 
            new { message, level = "info" });
    }
}
```

### Database Performance Tests
```csharp
public class DatabasePerformanceTests
{
    [Fact]
    public async Task Database_Should_Handle_Concurrent_Writes()
    {
        // Arrange
        var connectionString = "Server=(localdb)\\mssqllocaldb;Database=EmailSystemPerfTestDb;Trusted_Connection=true";
        var options = new DbContextOptionsBuilder<EmailDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        var concurrentOperations = 100;
        var stopwatch = Stopwatch.StartNew();

        // Act
        var tasks = Enumerable.Range(0, concurrentOperations)
            .Select(async i =>
            {
                using var context = new EmailDbContext(options);
                var application = TestDataFactory.CreateApplication();
                var email = TestDataFactory.CreateEmail(application.Id);

                context.Applications.Add(application);
                context.Emails.Add(email);
                await context.SaveChangesAsync();
                return i;
            });

        var results = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        Assert.Equal(concurrentOperations, results.Length);
        Assert.True(stopwatch.ElapsedMilliseconds < 30000, 
            $"Database operations took too long: {stopwatch.ElapsedMilliseconds}ms");

        // Verify data integrity
        using var verifyContext = new EmailDbContext(options);
        var applicationCount = await verifyContext.Applications.CountAsync();
        var emailCount = await verifyContext.Emails.CountAsync();

        Assert.Equal(concurrentOperations, applicationCount);
        Assert.Equal(concurrentOperations, emailCount);
    }
}
```

## 📊 Test Data Management

### Test Data Strategy
```csharp
public class TestDataManager
{
    private readonly EmailDbContext _context;

    public TestDataManager(EmailDbContext context)
    {
        _context = context;
    }

    public async Task SeedTestDataAsync()
    {
        // Create test applications
        var applications = Enumerable.Range(1, 10)
            .Select(i => new Application
            {
                Id = Guid.NewGuid(),
                ApplicantName = $"Test User {i}",
                ApplicantEmail = $"test{i}@example.com",
                ApplicationType = i % 3 == 0 ? "Loan" : i % 2 == 0 ? "Account" : "Card",
                Status = "Submitted",
                CreatedAt = DateTime.UtcNow.AddDays(-i)
            })
            .ToList();

        _context.Applications.AddRange(applications);

        // Create emails for each application
        foreach (var app in applications)
        {
            var email = new Email
            {
                Id = Guid.NewGuid(),
                ApplicationId = app.Id,
                TemplateId = GetTemplateId(app.ApplicationType),
                Subject = $"Confirmation for {app.ApplicationType}",
                Recipients = $"[\"{app.ApplicantEmail}\"]",
                TokensJson = "{}",
                Status = GetRandomEmailStatus(),
                CreatedAt = app.CreatedAt.AddMinutes(1)
            };

            _context.Emails.Add(email);

            // Add audit logs
            var statuses = GetEmailStatusProgression(email.Status);
            foreach (var (status, index) in statuses.Select((s, i) => (s, i)))
            {
                var auditLog = new EmailAuditLog
                {
                    Id = Guid.NewGuid(),
                    EmailId = email.Id,
                    Status = status,
                    Details = $"Email status changed to {status}",
                    CreatedAt = email.CreatedAt.AddMinutes(index * 2)
                };

                _context.EmailAuditLogs.Add(auditLog);
            }
        }

        await _context.SaveChangesAsync();
    }

    private string GetTemplateId(string applicationType)
    {
        return applicationType.ToLower() switch
        {
            "loan" => "loan-confirmation",
            "account" => "account-confirmation",
            "card" => "card-confirmation",
            _ => "general-confirmation"
        };
    }

    private EmailStatus GetRandomEmailStatus()
    {
        var random = new Random();
        return random.Next(100) switch
        {
            < 80 => EmailStatus.Completed,
            < 90 => EmailStatus.Processing,
            < 95 => EmailStatus.Created,
            _ => EmailStatus.Failed
        };
    }

    private List<EmailStatus> GetEmailStatusProgression(EmailStatus finalStatus)
    {
        var progression = new List<EmailStatus> { EmailStatus.Initiated, EmailStatus.Created };
        
        if (finalStatus == EmailStatus.Processing || finalStatus == EmailStatus.Completed || finalStatus == EmailStatus.Failed)
        {
            progression.Add(EmailStatus.Processing);
        }
        
        if (finalStatus != EmailStatus.Processing)
        {
            progression.Add(finalStatus);
        }

        return progression;
    }

    public async Task CleanupTestDataAsync()
    {
        _context.EmailAuditLogs.RemoveRange(_context.EmailAuditLogs);
        _context.EmailOutboxes.RemoveRange(_context.EmailOutboxes);
        _context.Emails.RemoveRange(_context.Emails);
        _context.Applications.RemoveRange(_context.Applications);
        await _context.SaveChangesAsync();
    }
}
```

### Mock Services
```csharp
public class MockEmailSender : IEmailSender
{
    private readonly List<EmailRequest> _sentEmails = new();
    private readonly bool _shouldFail;

    public MockEmailSender(bool shouldFail = false)
    {
        _shouldFail = shouldFail;
    }

    public IReadOnlyList<EmailRequest> SentEmails => _sentEmails.AsReadOnly();

    public async Task<EmailResponse> SendAsync(EmailRequest request, CancellationToken cancellationToken = default)
    {
        await Task.Delay(100, cancellationToken); // Simulate network delay

        _sentEmails.Add(request);

        if (_shouldFail)
        {
            return new EmailResponse
            {
                Success = false,
                ErrorMessage = "Mock email failure",
                SentAt = DateTime.UtcNow
            };
        }

        return new EmailResponse
        {
            Success = true,
            MessageId = Guid.NewGuid().ToString(),
            SentAt = DateTime.UtcNow
        };
    }

    public async Task<IEnumerable<EmailResponse>> SendManyAsync(IEnumerable<EmailRequest> requests, CancellationToken cancellationToken = default)
    {
        var tasks = requests.Select(request => SendAsync(request, cancellationToken));
        return await Task.WhenAll(tasks);
    }
}

public class MockEventPublisher : IEventPublisher
{
    private readonly List<(object eventData, string eventType)> _publishedEvents = new();

    public IReadOnlyList<(object eventData, string eventType)> PublishedEvents => _publishedEvents.AsReadOnly();

    public async Task PublishAsync<T>(T eventData, string eventType, CancellationToken cancellationToken = default) where T : class
    {
        await Task.Delay(50, cancellationToken);
        _publishedEvents.Add((eventData, eventType));
    }

    public async Task PublishManyAsync<T>(IEnumerable<T> events, string eventType, CancellationToken cancellationToken = default) where T : class
    {
        foreach (var eventData in events)
        {
            await PublishAsync(eventData, eventType, cancellationToken);
        }
    }
}
```

## 🚀 Continuous Integration

### GitHub Actions Test Workflow
```yaml
# .github/workflows/test.yml
name: Run Tests

on:
  push:
    branches: [ main, develop ]
  pull_request:
    branches: [ main ]

jobs:
  test:
    runs-on: ubuntu-latest
    
    services:
      sqlserver:
        image: mcr.microsoft.com/mssql/server:2022-latest
        env:
          SA_PASSWORD: TestPassword123!
          ACCEPT_EULA: Y
        ports:
          - 1433:1433
        options: >-
          --health-cmd "/opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P TestPassword123! -Q 'SELECT 1'"
          --health-interval 10s
          --health-timeout 5s
          --health-retries 5

    steps:
    - uses: actions/checkout@v3
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: 8.0.x
        
    - name: Setup Node.js
      uses: actions/setup-node@v3
      with:
        node-version: 18
        
    - name: Cache .NET packages
      uses: actions/cache@v3
      with:
        path: ~/.nuget/packages
        key: ${{ runner.os }}-nuget-${{ hashFiles('**/*.csproj') }}
        
    - name: Cache Node modules
      uses: actions/cache@v3
      with:
        path: |
          frontend/node_modules
          admin-dashboard/node_modules
        key: ${{ runner.os }}-node-${{ hashFiles('**/package-lock.json') }}

    - name: Restore .NET dependencies
      run: dotnet restore

    - name: Build .NET solution
      run: dotnet build --no-restore --configuration Release

    - name: Run .NET unit tests
      run: dotnet test --no-build --configuration Release --filter Category=Unit --logger trx --collect:"XPlat Code Coverage"

    - name: Run .NET integration tests
      run: dotnet test --no-build --configuration Release --filter Category=Integration --logger trx
      env:
        ConnectionStrings__DefaultConnection: "Server=localhost,1433;Database=EmailSystemTestDb;User Id=sa;Password=TestPassword123!;TrustServerCertificate=true"

    - name: Install frontend dependencies
      run: |
        cd frontend && npm ci
        cd ../admin-dashboard && npm ci

    - name: Run frontend tests
      run: |
        cd frontend && npm test -- --coverage --watchAll=false
        cd ../admin-dashboard && npm test -- --coverage --watchAll=false

    - name: Generate test report
      uses: dorny/test-reporter@v1
      if: success() || failure()
      with:
        name: .NET Tests
        path: "**/*.trx"
        reporter: dotnet-trx

    - name: Upload coverage reports
      uses: codecov/codecov-action@v3
      with:
        directory: ./coverage
        flags: unittests
        name: codecov-umbrella
```

### Test Automation Scripts
```bash
#!/bin/bash
# scripts/run-tests.sh

set -e

echo "🧪 Running Email System Test Suite"
echo "=================================="

# Set test environment variables
export ASPNETCORE_ENVIRONMENT=Testing
export ConnectionStrings__DefaultConnection="Server=(localdb)\\mssqllocaldb;Database=EmailSystemTestDb;Trusted_Connection=true"

# Start test infrastructure
echo "🐳 Starting test infrastructure..."
docker-compose -f docker-compose.test.yml up -d

# Wait for services to be ready
echo "⏳ Waiting for services to be ready..."
sleep 30

# Run .NET tests
echo "🔍 Running .NET unit tests..."
dotnet test --filter Category=Unit --logger "console;verbosity=detailed"

echo "🔗 Running .NET integration tests..."
dotnet test --filter Category=Integration --logger "console;verbosity=detailed"

echo "📡 Running SignalR tests..."
dotnet test --filter Category=SignalR --logger "console;verbosity=detailed"

# Run frontend tests
echo "📱 Running frontend tests..."
cd frontend
npm test -- --coverage --watchAll=false
cd ..

echo "📊 Running admin dashboard tests..."
cd admin-dashboard
npm test -- --coverage --watchAll=false
cd ..

# Run E2E tests if environment supports it
if command -v playwright &> /dev/null; then
    echo "🌐 Running E2E tests..."
    npx playwright test
fi

# Cleanup
echo "🧹 Cleaning up..."
docker-compose -f docker-compose.test.yml down

echo "✅ All tests completed successfully!"
```

## 📋 Testing Best Practices

### 1. Test Organization
```
tests/
├── Unit/                    # Fast, isolated tests
│   ├── Services/
│   ├── Controllers/
│   └── Models/
├── Integration/             # API and database tests
│   ├── API/
│   ├── Database/
│   └── SignalR/
├── E2E/                     # Browser automation tests
│   ├── CustomerJourney/
│   └── AdminWorkflow/
├── Performance/             # Load and stress tests
│   ├── Load/
│   └── Stress/
└── Shared/                  # Test utilities
    ├── Fixtures/
    ├── Factories/
    └── Mocks/
```

### 2. Test Naming Conventions
```csharp
