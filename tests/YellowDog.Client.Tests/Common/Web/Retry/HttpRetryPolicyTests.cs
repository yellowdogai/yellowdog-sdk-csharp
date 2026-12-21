using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

using YellowDog.Client.Common.Web.Errors;
using YellowDog.Client.Common.Web.Retry;

namespace YellowDog.Client.Tests.Common.Web.Retry;

public class HttpRetryPolicyTests
{
    private static HttpRetryPolicy CreatePolicy(int maxAttempts) =>
            new(maxAttempts, TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(5));

    private static int CountSends(HttpRetryPolicy policy, HttpMethod method, Exception error)
    {
        int sends = 0;
        try
        {
            policy.Execute<int>(method, () =>
            {
                sends++;
                throw error;
            });
        }
        catch (Exception thrown) when (thrown == error)
        {
        }
        return sends;
    }

    [Fact]
    public void Execute_RetriesServerErrors_UntilSuccess()
    {
        // given
        HttpRetryPolicy policy = CreatePolicy(maxAttempts: 3);
        int sends = 0;

        // when
        int result = policy.Execute(HttpMethod.Get, () =>
        {
            sends++;
            return sends < 3 ? throw new ServerErrorException(HttpStatusCode.InternalServerError, "boom") : 42;
        });

        // then
        Assert.Equal(42, result);
        Assert.Equal(3, sends);
    }

    [Fact]
    public void Execute_SendsOnceMoreThanMaxAttempts()
    {
        // given
        HttpRetryPolicy policy = CreatePolicy(maxAttempts: 3);
        ServerErrorException error = new(HttpStatusCode.InternalServerError, "boom");

        // when
        int sends = CountSends(policy, HttpMethod.Get, error);

        // then
        Assert.Equal(4, sends);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(503)]
    public void Execute_RetriesTooManyRequestsAndServerErrors(int statusCode)
    {
        // given
        HttpRetryPolicy policy = CreatePolicy(maxAttempts: 1);
        ServiceClientException error = statusCode < 500
                ? new ClientErrorException((HttpStatusCode)statusCode, "error")
                : new ServerErrorException((HttpStatusCode)statusCode, "error");

        // when
        int sends = CountSends(policy, HttpMethod.Post, error);

        // then
        Assert.Equal(2, sends);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    public void Execute_DoesNotRetryOtherClientErrors(int statusCode)
    {
        // given
        HttpRetryPolicy policy = CreatePolicy(maxAttempts: 3);
        ServiceClientException error = statusCode == 401
                ? new NotAuthorisedException("error")
                : new ClientErrorException((HttpStatusCode)statusCode, "error");

        // when
        int sends = CountSends(policy, HttpMethod.Get, error);

        // then
        Assert.Equal(1, sends);
    }

    [Fact]
    public void Execute_DoesNotRetryAnUnexpectedStatus()
    {
        // given
        HttpRetryPolicy policy = CreatePolicy(maxAttempts: 3);
        ServerErrorException error = new(HttpStatusCode.Redirect, "error");

        // when
        int sends = CountSends(policy, HttpMethod.Get, error);

        // then
        Assert.Equal(1, sends);
    }

    [Theory]
    [InlineData("GET", 2)]
    [InlineData("PUT", 2)]
    [InlineData("DELETE", 2)]
    [InlineData("POST", 1)]
    [InlineData("PATCH", 1)]
    public void Execute_RetriesATimeout_OnlyWhenIdempotent(string method, int expectedSends)
    {
        // given
        HttpRetryPolicy policy = CreatePolicy(maxAttempts: 1);
        TaskCanceledException error = new("timed out", new TimeoutException());

        // when
        int sends = CountSends(policy, new HttpMethod(method), error);

        // then
        Assert.Equal(expectedSends, sends);
    }

    [Theory]
    [InlineData(HttpRequestError.ConnectionError, 2)]
    [InlineData(HttpRequestError.NameResolutionError, 2)]
    [InlineData(HttpRequestError.ResponseEnded, 1)]
    [InlineData(HttpRequestError.Unknown, 1)]
    public void Execute_RetriesAPost_OnlyWhenItWasNotSent(HttpRequestError requestError, int expectedSends)
    {
        // given
        HttpRetryPolicy policy = CreatePolicy(maxAttempts: 1);
        HttpRequestException error = new(requestError, "failed");

        // when
        int sends = CountSends(policy, HttpMethod.Post, error);

        // then
        Assert.Equal(expectedSends, sends);
    }

    [Fact]
    public void Execute_RetriesAnyRequestErrorForGet()
    {
        // given
        HttpRetryPolicy policy = CreatePolicy(maxAttempts: 1);
        HttpRequestException error = new(HttpRequestError.ResponseEnded, "failed");

        // when
        int sends = CountSends(policy, HttpMethod.Get, error);

        // then
        Assert.Equal(2, sends);
    }

    [Fact]
    public void Execute_DoesNotRetryACallersCancellation()
    {
        // given
        HttpRetryPolicy policy = CreatePolicy(maxAttempts: 3);
        TaskCanceledException error = new("cancelled");

        // when
        int sends = CountSends(policy, HttpMethod.Get, error);

        // then
        Assert.Equal(1, sends);
    }
}
