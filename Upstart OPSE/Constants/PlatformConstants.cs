namespace Upstart.Constants
{
    public static class VerificationStatus
    {
        public const string Pending = "Pending";
        public const string Submitted = "Submitted";
        public const string Verified = "Verified";
        public const string Rejected = "Rejected";
    }

    public static class NotificationTypes
    {
        public const string Platform = "Platform";
        public const string Profile = "Profile";
        public const string AdminBroadcast = "AdminBroadcast";
        public const string Booking = "Booking";
        public const string Connection = "Connection";
        public const string Inquiry = "Inquiry";
        public const string Order = "Order";
        public const string Payment = "Payment";
        public const string Message = "Message";
    }

    public static class ServiceProviderRoles
    {
        public static readonly string[] All =
        {
            AppRoles.Mentor,
            AppRoles.Vendor,
            AppRoles.Marketing,
            AppRoles.Courier
        };
    }

    public static class ConnectionStatuses
    {
        public const string Pending = "Pending";
        public const string Accepted = "Accepted";
        public const string Declined = "Declined";
        public const string Cancelled = "Cancelled";
    }
    public static class ConnectionRelationshipStatuses
    {
        public const string None = "None";
        public const string PendingOutgoing = "PendingOutgoing";
        public const string PendingIncoming = "PendingIncoming";
        public const string Connected = "Connected";
        public const string Declined = "Declined";
        public const string Cancelled = "Cancelled";
    }

    public static class ConnectionLimits
    {
        public const int IntroMessageMaxLength = 500;
    }
}
