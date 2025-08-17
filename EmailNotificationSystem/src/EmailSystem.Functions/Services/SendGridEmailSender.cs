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
