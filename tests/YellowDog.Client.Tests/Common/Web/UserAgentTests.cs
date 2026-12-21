using System.Net.Http;
using System.Text.RegularExpressions;

using YellowDog.Client.Common.Web;

namespace YellowDog.Client.Tests.Common.Web;

public partial class UserAgentTests
{
    [Fact]
    public void AddHeader_ListsApplicationProductsInOrderAfterTheSdkAndDotnet()
    {
        // given
        UserAgent userAgent = new(
                new Product("yellowdog-sdk-csharp", "0.1.0"),
                new Product("framework", "2.0"),
                new Product("my-app", "1.2.0"));
        using HttpRequestMessage request = new();

        // when
        userAgent.AddHeader(request);

        // then
        Assert.Matches(
                SdkDotnetThenApplication(),
                request.Headers.UserAgent.ToString());
    }

    [GeneratedRegex(@"^yd/1\.1\.0 yellowdog-sdk-csharp/0\.1\.0 dotnet/\S+ framework/2\.0 my-app/1\.2\.0$")]
    private static partial Regex SdkDotnetThenApplication();
}
