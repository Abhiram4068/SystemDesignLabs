using EMS.Service.Configurations;
using EMS.Service.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EMS.Service.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IOptions<EmailSettings> emailOptions,
        ILogger<EmailService> logger)
    {
        _emailSettings = emailOptions.Value;
        _logger = logger;
    }

    //method to send mail when the admin creates the user
    public async Task SendUserCredentialsAsync(
        string employeeName,
        string email,
        string temporaryPassword)
    {
        _logger.LogInformation("Preparing credentials email for employee {EmployeeName} ({Email}).", employeeName, email);

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(
            _emailSettings.SenderName,
            _emailSettings.SenderEmail));

        message.To.Add(MailboxAddress.Parse(email));

        message.Subject = "Employee Management System - Login Credentials";

        message.Body = new TextPart("plain")
        {
            Text =
$@"Hello {employeeName},

Your Employee Management System account has been created.

Login Email:
{email}

Temporary Password:
{temporaryPassword}

Login URL:
{_emailSettings.LoginUrl}

Please log in and change your password immediately.

Regards,
EMS Team"
        };

        using var smtp = new SmtpClient();

        try
        {
            _logger.LogInformation("Connecting to SMTP server {SmtpServer}:{Port} for email destination {Email}.", _emailSettings.SmtpServer, _emailSettings.Port, email);

            await smtp.ConnectAsync(
                _emailSettings.SmtpServer,
                _emailSettings.Port,
                SecureSocketOptions.StartTls);

            await smtp.AuthenticateAsync(
                _emailSettings.Username,
                _emailSettings.Password);

            await smtp.SendAsync(message);

            await smtp.DisconnectAsync(true);

            _logger.LogInformation("Successfully sent credentials email to {Email}.", email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send credentials email to {Email} via SMTP server {SmtpServer}:{Port}.", email, _emailSettings.SmtpServer, _emailSettings.Port);
            throw;
        }
    }


    //method to send mail when the admin resets password for the user
    public async Task SendPasswordResetEmailAsync(
    string employeeName,
    string email,
    string temporaryPassword)
    {
        _logger.LogInformation("Preparing password reset email for employee {EmployeeName} ({Email}).", employeeName, email);

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(
            _emailSettings.SenderName,
            _emailSettings.SenderEmail));

        message.To.Add(MailboxAddress.Parse(email));

        message.Subject = "Employee Management System - Password Reset";

        message.Body = new TextPart("plain")
        {
            Text =
    $@"Hello {employeeName},

Your Employee Management System password has been reset by an administrator.

Login Email:
{email}

Temporary Password:
{temporaryPassword}

Login URL:
{_emailSettings.LoginUrl}

Please log in using this temporary password and change your password immediately.

If you did not expect this password reset, please contact your administrator.

Regards,
EMS Team"
        };

        using var smtp = new SmtpClient();

        try
        {
            _logger.LogInformation(
                "Connecting to SMTP server {SmtpServer}:{Port} for email destination {Email}.",
                _emailSettings.SmtpServer,
                _emailSettings.Port,
                email);

            await smtp.ConnectAsync(
                _emailSettings.SmtpServer,
                _emailSettings.Port,
                SecureSocketOptions.StartTls);

            await smtp.AuthenticateAsync(
                _emailSettings.Username,
                _emailSettings.Password);

            await smtp.SendAsync(message);

            await smtp.DisconnectAsync(true);

            _logger.LogInformation("Successfully sent password reset email to {Email}.", email);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to send password reset email to {Email} via SMTP server {SmtpServer}:{Port}.",
                email,
                _emailSettings.SmtpServer,
                _emailSettings.Port);

            throw;
        }
    }
}