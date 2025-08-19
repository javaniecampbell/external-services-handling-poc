// (Update to include SignalR)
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

        // SignalR service
        services.AddSingleton<ISignalRService, SignalRService>();
    })
    .Build();

host.Run();
