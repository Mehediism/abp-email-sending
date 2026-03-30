using Acme.EmailSending.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace Acme.EmailSending.Permissions;

public class EmailSendingPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(EmailSendingPermissions.GroupName, L("Permission:EmailSending"));

        var emailsPermission = myGroup.AddPermission(
            EmailSendingPermissions.Emails.Default,
            L("Permission:Emails"));

        emailsPermission.AddChild(
            EmailSendingPermissions.Emails.Send,
            L("Permission:Emails.Send"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<EmailSendingResource>(name);
    }
}
