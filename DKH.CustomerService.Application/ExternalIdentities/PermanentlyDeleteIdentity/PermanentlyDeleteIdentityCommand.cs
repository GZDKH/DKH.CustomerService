namespace DKH.CustomerService.Application.ExternalIdentities.PermanentlyDeleteIdentity;

public sealed record PermanentlyDeleteIdentityCommand(Guid IdentityId) : IRequest;
