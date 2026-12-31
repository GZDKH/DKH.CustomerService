namespace DKH.CustomerService.Application.Profiles.PermanentlyDeleteProfile;

public sealed record PermanentlyDeleteProfileCommand(Guid ProfileId) : IRequest;
