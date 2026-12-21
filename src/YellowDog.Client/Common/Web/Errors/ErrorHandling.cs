using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;

using YellowDog.Client.Model;

namespace YellowDog.Client.Common.Web.Errors;

internal static class ErrorHandling
{
    /// <summary>
    /// Throws a typed <see cref="ServiceClientException"/> if the response is not a success -
    /// a 401 becomes <see cref="NotAuthorisedException"/>, other 4xx become
    /// <see cref="ClientErrorException"/>, and 5xx (or anything else unexpected) become
    /// <see cref="ServerErrorException"/>.
    /// </summary>
    public static void ThrowIfSuccessStatusCodeIsFalse(HttpResponseMessage response, JsonSerializerOptions jsonOptions)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        HttpStatusCode statusCode = response.StatusCode;
        ErrorResponse? errorResponse = TryReadErrorResponse(response, jsonOptions);
        string message = errorResponse?.Message ?? $"{(int)statusCode} {statusCode}";
        string[] detail = errorResponse?.Detail?.ToArray() ?? [];

        if (statusCode == HttpStatusCode.Unauthorized)
        {
            throw new NotAuthorisedException(message, detail);
        }

        int statusCodeValue = (int)statusCode;
        if (statusCodeValue is >= 400 and < 500)
        {
            throw new ClientErrorException(statusCode, message, detail);
        }

        throw new ServerErrorException(statusCode, message, detail);
    }

    private static ErrorResponse? TryReadErrorResponse(HttpResponseMessage response, JsonSerializerOptions jsonOptions)
    {
        try
        {
            using Stream contentStream = response.Content.ReadAsStream();
            using MemoryStream buffer = new();
            contentStream.CopyTo(buffer);

            if (buffer.Length == 0)
            {
                return null;
            }

            buffer.Position = 0;
            return JsonSerializer.Deserialize<ErrorResponse>(buffer, jsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
