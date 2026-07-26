namespace EMS.Service.Interfaces;

public interface IEmailService
{
    Task SendUserCredentialsAsync(
        string employeeName,
        string email,
        string temporaryPassword);

    Task SendPasswordResetEmailAsync(
    string employeeName,
    string email,
    string temporaryPassword);
}