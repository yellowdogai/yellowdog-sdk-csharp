using System.Net;
using System.Net.Http;

using YellowDog.Client.Common.Web;
using YellowDog.Client.Common.Web.Errors;

namespace YellowDog.Client.Tests.Common.Web.Errors;

public class ErrorHandlingTests
{
    private static HttpResponseMessage Response(HttpStatusCode statusCode, string? errorJson = null) => new(statusCode)
    {
        Content = new StringContent(errorJson ?? "")
    };

    [Fact]
    public void Success_DoesNotThrow()
    {
        using HttpResponseMessage response = Response(HttpStatusCode.OK);

        ErrorHandling.ThrowIfSuccessStatusCodeIsFalse(response, JsonOptionsFactory.Create());
    }

    [Fact]
    public void Unauthorized_ThrowsNotAuthorisedException()
    {
        using HttpResponseMessage response = Response(HttpStatusCode.Unauthorized, """{"errorType":"AUTH","message":"bad key"}""");

        NotAuthorisedException exception = Assert.Throws<NotAuthorisedException>(() =>
                ErrorHandling.ThrowIfSuccessStatusCodeIsFalse(response, JsonOptionsFactory.Create()));

        Assert.Equal("bad key", exception.Message);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    public void OtherFourXx_ThrowsClientErrorException(HttpStatusCode statusCode)
    {
        using HttpResponseMessage response = Response(statusCode, """{"errorType":"VALIDATION","message":"invalid"}""");

        ClientErrorException exception = Assert.Throws<ClientErrorException>(() =>
                ErrorHandling.ThrowIfSuccessStatusCodeIsFalse(response, JsonOptionsFactory.Create()));

        Assert.Equal(statusCode, exception.HttpStatusCode);
        Assert.Equal("invalid", exception.Message);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public void FiveXx_ThrowsServerErrorException(HttpStatusCode statusCode)
    {
        using HttpResponseMessage response = Response(statusCode);

        ServerErrorException exception = Assert.Throws<ServerErrorException>(() =>
                ErrorHandling.ThrowIfSuccessStatusCodeIsFalse(response, JsonOptionsFactory.Create()));

        Assert.Equal(statusCode, exception.HttpStatusCode);
    }

    [Fact]
    public void MissingOrUnparsableErrorBody_FallsBackToStatusCodeMessage()
    {
        using HttpResponseMessage response = Response(HttpStatusCode.InternalServerError, "not json");

        ServerErrorException exception = Assert.Throws<ServerErrorException>(() =>
                ErrorHandling.ThrowIfSuccessStatusCodeIsFalse(response, JsonOptionsFactory.Create()));

        Assert.Equal("500 InternalServerError", exception.Message);
    }

    [Fact]
    public void ErrorDetail_IsPropagated()
    {
        using HttpResponseMessage response = Response(HttpStatusCode.BadRequest, """{"errorType":"VALIDATION","message":"invalid","detail":["field a is required","field b is required"]}""");

        ClientErrorException exception = Assert.Throws<ClientErrorException>(() =>
                ErrorHandling.ThrowIfSuccessStatusCodeIsFalse(response, JsonOptionsFactory.Create()));

        Assert.Equal(["field a is required", "field b is required"], exception.Detail);
    }

    [Fact]
    public void ErrorDetail_IsFoldedIntoMessage()
    {
        using HttpResponseMessage response = Response(HttpStatusCode.BadRequest, """{"errorType":"VALIDATION","message":"invalid","detail":["field a is required","field b is required"]}""");

        ClientErrorException exception = Assert.Throws<ClientErrorException>(() =>
                ErrorHandling.ThrowIfSuccessStatusCodeIsFalse(response, JsonOptionsFactory.Create()));

        Assert.Equal("invalid: field a is required; field b is required", exception.Message);
    }
}
