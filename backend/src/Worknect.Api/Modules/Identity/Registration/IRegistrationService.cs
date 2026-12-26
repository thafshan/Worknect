namespace Worknect.Api.Modules.Identity.Registration;

public interface IRegistrationService
{
    Task<RegistrationResult> RegisterAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default
    );
}