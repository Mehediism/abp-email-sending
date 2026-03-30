using System.Threading.Tasks;
using Acme.EmailSending.Localization;
using Acme.EmailSending.MultiTenancy;
using Acme.EmailSending.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Identity.Web.Navigation;
using Volo.Abp.SettingManagement.Web.Navigation;
using Volo.Abp.TenantManagement.Web.Navigation;
using Volo.Abp.UI.Navigation;

namespace Acme.EmailSending.Web.Menus;

public class EmailSendingMenuContributor : IMenuContributor
{
    public async Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            await ConfigureMainMenuAsync(context);
        }
    }

    private async Task ConfigureMainMenuAsync(MenuConfigurationContext context)
    {
        var administration = context.Menu.GetAdministration();
        var l = context.GetLocalizer<EmailSendingResource>();
        var authorizationService = context.ServiceProvider.GetRequiredService<IAuthorizationService>();

        context.Menu.Items.Insert(
            0,
            new ApplicationMenuItem(
                EmailSendingMenus.Home,
                l["Menu:Home"],
                "~/",
                icon: "fas fa-home",
                order: 0
            )
        );

        if (await authorizationService.IsGrantedAsync(EmailSendingPermissions.Emails.Default))
        {
            var emailsMenu = new ApplicationMenuItem(
                EmailSendingMenus.Emails,
                l["Menu:Emails"],
                icon: "fas fa-envelope",
                order: 1);

            emailsMenu.AddItem(new ApplicationMenuItem(
                EmailSendingMenus.SendEmail,
                l["Menu:SendEmail"],
                url: "/Emails/Send",
                icon: "fas fa-paper-plane"));

            emailsMenu.AddItem(new ApplicationMenuItem(
                EmailSendingMenus.EmailLogs,
                l["Menu:EmailLogs"],
                url: "/Emails/Logs",
                icon: "fas fa-list"));

            context.Menu.Items.Insert(1, emailsMenu);
        }

        if (MultiTenancyConsts.IsEnabled)
        {
            administration.SetSubItemOrder(TenantManagementMenuNames.GroupName, 1);
        }
        else
        {
            administration.TryRemoveMenuItem(TenantManagementMenuNames.GroupName);
        }

        administration.SetSubItemOrder(IdentityMenuNames.GroupName, 2);
        administration.SetSubItemOrder(SettingManagementMenuNames.GroupName, 3);
    }
}
