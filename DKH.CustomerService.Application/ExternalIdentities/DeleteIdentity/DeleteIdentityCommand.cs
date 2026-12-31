namespace DKH.CustomerService.Application.ExternalIdentities.DeleteIdentity;

public sealed record DeleteIdentityCommand(Guid IdentityId) : IRequest;
