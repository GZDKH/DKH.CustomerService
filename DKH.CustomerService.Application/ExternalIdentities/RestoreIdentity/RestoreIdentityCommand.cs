using DKH.CustomerService.Domain.Entities.ExternalIdentity;

namespace DKH.CustomerService.Application.ExternalIdentities.RestoreIdentity;

public sealed record RestoreIdentityCommand(Guid IdentityId) : IRequest<CustomerExternalIdentityEntity>;
