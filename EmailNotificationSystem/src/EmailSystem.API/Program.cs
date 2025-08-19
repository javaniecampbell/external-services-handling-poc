using EmailSystem.API.Services;
using EmailSystem.API.Hubs;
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
builder.Services.AddScoped<INotificationService, SignalRNotificationService>();
builder.Services.AddHostedService<OutboxProcessorService>();

// SignalR
builder.Services.AddSignalR();

// CORS for SignalR
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAllOrigins", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:3001", "http://frontend", "http://admin-dashboard")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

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
app.UseCors("AllowAllOrigins");
app.UseAuthorization();
app.MapControllers();

// Map SignalR Hub
app.MapHub<EmailNotificationHub>("/emailHub");

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<EmailDbContext>();
    await context.Database.EnsureCreatedAsync();
}

app.Run();
