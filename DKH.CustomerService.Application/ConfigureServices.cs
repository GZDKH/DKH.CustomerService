using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DKH.CustomerService.Application;

public static class ConfigureServices
{
    public static void AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        _ = configuration;
        var assembly = Assembly.GetExecutingAssembly();

        services.AddValidatorsFromAssembly(assembly);
        services.AddScoped<ContactVerification.IContactVerificationUseCases, ContactVerification.ContactVerificationUseCases>();
        services.AddScoped<CustomerAccounts.CustomerJournalAccounts>();
        services.AddScoped<CustomerAccounts.CurrentActiveProfileBinding>();
        services.AddScoped<CustomerAccounts.CustomerStorefrontMembership>();
        services.AddScoped<NotificationRecipients.CurrentNotificationRecipient>();
    }
}
