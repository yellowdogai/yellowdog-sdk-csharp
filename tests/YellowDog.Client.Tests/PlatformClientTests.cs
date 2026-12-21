using YellowDog.Client.Model;

namespace YellowDog.Client.Tests;

public class PlatformClientTests
{
    [Theory]
    [InlineData(null, "key-secret")]
    [InlineData("key-id", " ")]
    public void Create_WithoutApiKeyIdOrSecret_ThrowsArgumentException(string? id, string? secret)
    {
        // given
        ApiKey apiKey = new() { Id = id, Secret = secret };

        // when
        ArgumentException exception = Assert.Throws<ArgumentException>(
                () => PlatformClient.Create(new ServicesSchema(), apiKey));

        // then
        Assert.Equal("apiKey", exception.ParamName);
    }
}
