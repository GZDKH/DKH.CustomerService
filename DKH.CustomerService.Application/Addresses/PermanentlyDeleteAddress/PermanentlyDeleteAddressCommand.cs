namespace DKH.CustomerService.Application.Addresses.PermanentlyDeleteAddress;

public sealed record PermanentlyDeleteAddressCommand(Guid AddressId) : IRequest;
