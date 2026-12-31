namespace DKH.CustomerService.Application.NotificationRecipients;

public sealed class NotificationRecipientChangedException() : Exception("Current notification recipient source changed or expired.");
