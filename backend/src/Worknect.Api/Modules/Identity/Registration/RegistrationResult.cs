namespace Worknect.Api.Modules.Identity.Registration;

public enum RegistrationStatus
{
    Created,
    InvalidInput,
    AlreadyExists
}

public sealed record RegistrationResult(
    RegistrationStatus Status,
    Guid? UserId = null
);