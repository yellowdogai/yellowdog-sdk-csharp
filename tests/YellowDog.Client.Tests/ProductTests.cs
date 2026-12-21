namespace YellowDog.Client.Tests;

public class ProductTests
{
    [Theory]
    [InlineData("my-app_1.2!#$%&'*+-.^_`|~", "my-app_1.2!#$%&'*+-.^_`|~")]
    [InlineData("  my app\t1  ", "my_app_1")]
    [InlineData("my/app", "my#app")]
    [InlineData("my\u0007app", "myapp")]
    [InlineData("my:café", "my_caf_")]
    [InlineData(" ", "unknown")]
    // Java's whitespace, not .NET's, so every SDK sends the same token.
    [InlineData(" app", "_app")]
    [InlineData("a\u001Fb", "a_b")]
    [InlineData("a\u0085b", "ab")]
    public void Constructor_SendsATokenInPlaceOfAnyOtherValue(string value, string expected)
    {
        // when
        Product product = new(value, value);

        // then
        Assert.Equal(expected, product.Name);
        Assert.Equal(expected, product.Version);
    }
}
