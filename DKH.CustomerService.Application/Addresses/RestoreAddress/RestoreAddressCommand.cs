using DKH.CustomerService.Domain.Entities.CustomerAddress;

namespace DKH.CustomerService.Application.Addresses.RestoreAddress;

public sealed record RestoreAddressCommand(Guid AddressId) : IRequest<CustomerAddressEntity>;
