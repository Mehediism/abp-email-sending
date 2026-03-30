using Microsoft.AspNetCore.Builder;
using Acme.EmailSending;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();

builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("Acme.EmailSending.Web.csproj");
await builder.RunAbpModuleAsync<EmailSendingWebTestModule>(applicationName: "Acme.EmailSending.Web" );

public partial class Program
{
}
