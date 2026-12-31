using DKH.CustomerService.Domain.Entities.CustomerProfile;

namespace DKH.CustomerService.Application.Profiles.RestoreProfile;

public sealed record RestoreProfileCommand(Guid ProfileId) : IRequest<CustomerProfileEntity>;
