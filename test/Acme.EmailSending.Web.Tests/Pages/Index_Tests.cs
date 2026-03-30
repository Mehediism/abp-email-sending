using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Acme.EmailSending.Pages;

public class Index_Tests : EmailSendingWebTestBase
{
    [Fact]
    public async Task Welcome_Page()
    {
        var response = await GetResponseAsStringAsync("/");
        response.ShouldNotBeNull();
    }
}
