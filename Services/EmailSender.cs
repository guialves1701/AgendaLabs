using Azure;
using Azure.Communication.Email;
using Microsoft.Extensions.Options;

namespace AgendaLabs.Services;

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody);
}

public class EmailSettings
{
    public bool Enabled { get; set; }

    /// <summary>Connection string do recurso Azure Communication Services (endpoint=...;accesskey=...).</summary>
    public string? ConnectionString { get; set; }

    /// <summary>Remetente verificado no domínio do ACS, ex.: DoNotReply@xxxx.azurecomm.net</summary>
    public string? SenderAddress { get; set; }
}

/// <summary>
/// Envio pelo Azure Communication Services Email.
/// Com Email:Enabled = false (ou sem configuração) o e-mail apenas é registrado no log.
/// Falhas são registradas e nunca derrubam a operação principal.
/// </summary>
public class AcsEmailSender : IEmailSender
{
    private readonly EmailSettings _settings;
    private readonly ILogger<AcsEmailSender> _logger;
    private readonly EmailClient? _client;

    public AcsEmailSender(IOptions<EmailSettings> options, ILogger<AcsEmailSender> logger)
    {
        _settings = options.Value;
        _logger = logger;

        if (_settings.Enabled
            && !string.IsNullOrWhiteSpace(_settings.ConnectionString)
            && !string.IsNullOrWhiteSpace(_settings.SenderAddress))
        {
            var clientOptions = new EmailClientOptions();
            clientOptions.Retry.MaxRetries = 2;
            clientOptions.Retry.NetworkTimeout = TimeSpan.FromSeconds(10);
            _client = new EmailClient(_settings.ConnectionString, clientOptions);
        }
        else if (_settings.Enabled)
        {
            _logger.LogWarning("Email:Enabled = true, mas Email:ConnectionString ou Email:SenderAddress não foram configurados. E-mails não serão enviados.");
        }
    }

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        if (_client is null)
        {
            _logger.LogInformation("[E-mail desabilitado] Para: {To} | Assunto: {Subject}", to, subject);
            return;
        }

        try
        {
            // WaitUntil.Started: o ACS aceita a mensagem e entrega em segundo plano (não trava a requisição).
            var operation = await _client.SendAsync(
                WaitUntil.Started,
                senderAddress: _settings.SenderAddress!,
                recipientAddress: to,
                subject: subject,
                htmlContent: htmlBody);

            _logger.LogInformation("E-mail enviado ao ACS para {To} ({Subject}). OperationId: {OperationId}", to, subject, operation.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enviar e-mail para {To} via Azure Communication Services", to);
        }
    }
}
