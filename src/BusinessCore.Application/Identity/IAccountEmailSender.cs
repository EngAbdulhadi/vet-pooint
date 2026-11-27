namespace BusinessCore.Application.Identity;

public enum AccountEmailPurpose { ConfirmEmail, ResetPassword }

public interface IAccountEmailSender
{
    Task SendAsync(string recipient, AccountEmailPurpose purpose, Uri link, CancellationToken cancellationToken);
}
