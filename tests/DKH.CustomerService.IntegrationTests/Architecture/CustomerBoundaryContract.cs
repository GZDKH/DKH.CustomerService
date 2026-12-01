using DKH.CommerceNetworkService.IntegrationTests.Architecture;

namespace DKH.CustomerService.IntegrationTests.Architecture;

internal static class CustomerBoundaryContract
{
    internal static readonly string[] Repositories =
    [
        "DKH.CustomerService.Application.Abstractions.ICustomerRepository",
        "DKH.CustomerService.Application.Abstractions.IAppDbContext",
        "Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade",
        "Microsoft.EntityFrameworkCore.ChangeTracking.ChangeTracker",
        "Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions",
        "System.Data.IDbConnection",
        "System.Data.IDbCommand",
        "System.Data.Common.DbConnection",
        "System.Data.Common.DbCommand",
        "Npgsql.NpgsqlConnection",
        "Npgsql.NpgsqlCommand",
    ];

    internal static readonly string[] Applications =
    [
        "DKH.CustomerService.Application.ContactVerification.IContactVerificationUseCases",
        "DKH.CustomerService.Application.CustomerAccounts.CustomerJournalAccounts",
        "DKH.CustomerService.Application.CustomerAccounts.CurrentActiveProfileBinding",
        "DKH.CustomerService.Application.CustomerAccounts.CustomerStorefrontMembership",
        "DKH.CustomerService.Application.NotificationRecipients.CurrentNotificationRecipient",
        "DKH.CustomerService.Application.NotificationRecipients.NotificationRecipientIdentity",
        "DKH.CustomerService.Application.DeliveryContacts.DeliveryContactInputs",
        "MediatR.IMediator",
        "MediatR.ISender",
    ];

    internal static readonly string[] Decisions =
    [
        "DKH.CustomerService.Domain.Authorization.CustomerAccessGrantEntity",
        "DKH.CustomerService.Domain.Entities.CustomerAccount.CustomerAccountEntity",
        "DKH.CustomerService.Domain.Entities.CustomerAccount.LinkedCustomerIdentityEntity",
        "DKH.CustomerService.Domain.Entities.CustomerAddress.CustomerAddressEntity",
        "DKH.CustomerService.Domain.Entities.CustomerProfile.CustomerProfileEntity",
        "DKH.CustomerService.Domain.Entities.DeliveryContact.DeliveryContactAuthority",
        "DKH.CustomerService.Domain.Entities.DeliveryContact.DeliveryContactConsentEntity",
        "DKH.CustomerService.Domain.Entities.DeliveryContact.DeliveryContactLeaseEntity",
        "DKH.CustomerService.Domain.Entities.DeliveryContact.DeliveryContactPurpose",
        "DKH.CustomerService.Domain.Entities.DeliveryContact.DeliveryContactRevisionEntity",
        "DKH.CustomerService.Domain.Entities.DeliveryContact.DeliveryContactScope",
        "DKH.CustomerService.Domain.Entities.ExperienceJournal.ExperienceEntryEntity",
        "DKH.CustomerService.Domain.Entities.ExperienceJournal.ExperienceMutationOperation",
        "DKH.CustomerService.Domain.Entities.ExperienceJournal.ExperienceMutationReceiptEntity",
        "DKH.CustomerService.Domain.Entities.ExperienceJournal.ExperienceMutationResult",
        "DKH.CustomerService.Domain.Entities.ExperienceJournal.ExperienceProfileSnapshotEntity",
        "DKH.CustomerService.Domain.Entities.ExperienceJournal.ExperienceRevisionConflictException",
        "DKH.CustomerService.Domain.Entities.ExperienceJournal.ExperienceRevisionEntity",
        "DKH.CustomerService.Domain.Entities.ExperienceJournal.ExperienceRevisionObservationEntity",
        "DKH.CustomerService.Domain.Entities.ExperienceJournal.ExperienceUnknownReferenceEntity",
        "DKH.CustomerService.Domain.Entities.ExternalIdentity.CustomerExternalIdentityEntity",
        "DKH.CustomerService.Domain.Entities.ProductCollection.ProductCollectionItemEntity",
        "DKH.CustomerService.Domain.Entities.ProductCollection.ProductCollectionStatus",
        "DKH.CustomerService.Domain.Entities.ProductCollection.ProductExperienceEntity",
        "DKH.CustomerService.Domain.Entities.ProductCollection.ProductExperienceObservationEntity",
        "DKH.CustomerService.Domain.Entities.ProductCollection.ProductExperienceObservationRole",
        "DKH.CustomerService.Domain.Entities.ProductCollection.ProductExperienceObservationRules",
        "DKH.CustomerService.Domain.Entities.ProductCollection.ProductExperienceObservationValueType",
        "DKH.CustomerService.Domain.Entities.ProductCollection.ProductExperienceTagEntity",
        "DKH.CustomerService.Domain.Entities.StorefrontMembership.StorefrontMembershipEntity",
        "DKH.CustomerService.Domain.Entities.WishlistItem.WishlistItemEntity",
        "DKH.CustomerService.Domain.Enums.AccountStatusType",
        "DKH.CustomerService.Domain.Enums.CustomerAccountReconciliationStatusType",
        "DKH.CustomerService.Domain.Enums.CustomerAccountStatusType",
        "DKH.CustomerService.Domain.Enums.StorefrontMembershipStatusType",
        "DKH.CustomerService.Domain.Events.CustomerAccountCreatedDomainEvent",
        "DKH.CustomerService.Domain.Events.CustomerCreatedDomainEvent",
        "DKH.CustomerService.Domain.Events.CustomerSegmentChangedDomainEvent",
        "DKH.CustomerService.Domain.Events.CustomerUpdatedDomainEvent",
        "DKH.CustomerService.Domain.Events.StorefrontMembershipCreatedDomainEvent",
        "DKH.CustomerService.Domain.ValueObjects.AccountStatus",
        "DKH.CustomerService.Domain.ValueObjects.ContactVerification",
        "DKH.CustomerService.Domain.ValueObjects.CustomerPreferences",
        "DKH.CustomerService.Domain.ValueObjects.ExperienceCanonicalJson",
        "DKH.CustomerService.Domain.ValueObjects.ExperienceContent",
        "DKH.CustomerService.Domain.ValueObjects.ExperienceFrozenDefinition",
        "DKH.CustomerService.Domain.ValueObjects.ExperienceFrozenOption",
        "DKH.CustomerService.Domain.ValueObjects.ExperienceFrozenUnit",
        "DKH.CustomerService.Domain.ValueObjects.ExperienceObservationValue",
        "DKH.CustomerService.Domain.ValueObjects.ExperienceOccurrence",
        "DKH.CustomerService.Domain.ValueObjects.ExperienceTarget",
        "DKH.CustomerService.Domain.ValueObjects.ExperienceTimePrecision",
    ];

    internal static readonly string[] Technical =
    [
        "DKH.CustomerService.Api.Journal.CustomerJournalOwnerResolver",
        "DKH.Platform.Authorization.ResourceAccess.IResourceAccessChecker",
        "DKH.Platform.Authorization.ResourceAccess.IResourceAccessGrantsService",
        "DKH.Platform.Identity.IPlatformCurrentUser",
    ];

    internal static ProductionRoles Roles(string transport, string method, string declarationId)
        => new(transport, method, Repositories, Applications, Decisions, Technical, declarationId);
}
