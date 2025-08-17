namespace SharedServices.Email.Abstractions;

public interface IEmailSender
{
    Task<EmailResponse> SendAsync(EmailRequest request, CancellationToken cancellationToken = default);
    Task<IEnumerable<EmailResponse>> SendManyAsync(IEnumerable<EmailRequest> requests, CancellationToken cancellationToken = default);
}
