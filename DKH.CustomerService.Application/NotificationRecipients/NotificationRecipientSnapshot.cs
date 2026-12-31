namespace DKH.CustomerService.Application.NotificationRecipients;

/// <summary>Current private DATA; canonical account identity is not a profile or user UUID.
/// No field delegates the buyer or establishes later dispatch/provider success.</summary>
public sealed record NotificationRecipientSnapshot(Guid CustomerProfileId, Guid StorefrontId,
    string CanonicalIssuer, string CanonicalSubject, string Email, NotificationEmailEligibility EmailEligibility,
    DateTimeOffset? EmailVerifiedAt, bool EmailNotificationsEnabled, bool TelegramNotificationsEnabled,
    bool SmsNotificationsEnabled, string PreferredLanguage, DateTimeOffset ObservedAt, DateTimeOffset ReadValidUntil);
