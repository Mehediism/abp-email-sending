namespace Acme.EmailSending.Permissions;

public static class EmailSendingPermissions
{
    public const string GroupName = "EmailSending";

    public static class Emails
    {
        public const string Default = GroupName + ".Emails";
        public const string Send = Default + ".Send";
    }
}
