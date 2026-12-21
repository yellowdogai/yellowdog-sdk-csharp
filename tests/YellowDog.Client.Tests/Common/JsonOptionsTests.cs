using System.Text.Json;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Model;

namespace YellowDog.Client.Tests.Common;

public class JsonOptionsTests
{
    private static readonly JsonSerializerOptions Options = JsonOptionsFactory.Create();

    [Fact]
    public void Deserialize_WithoutRequiredProperty_Reads()
    {
        // given
        const string json = """{"id":"ns-1"}""";

        // when
        Namespace? @namespace = JsonSerializer.Deserialize<Namespace>(json, Options);

        // then
        Assert.Equal("ns-1", @namespace!.Id);
    }
}
