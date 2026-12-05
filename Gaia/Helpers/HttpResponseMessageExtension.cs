using System.Runtime.CompilerServices;
using Gaia.Models;

namespace Gaia.Helpers;

public static class HttpResponseMessageExtension
{
    public static ConfiguredValueTaskAwaitable<Result> ValidateStatusCodeAsync(
        this HttpResponseMessage httpResponse
    )
    {
        return ValidateStatusCodeCore(httpResponse).ConfigureAwait(false);
    }

    private static async ValueTask<Result> ValidateStatusCodeCore(
        this HttpResponseMessage httpResponse
    )
    {
        if (httpResponse.IsSuccessStatusCode)
        {
            return Result.Ok;
        }

        var content = await httpResponse.Content.ReadAsStringAsync();

        return new HttpStatusCodeValidationError(
            httpResponse.StatusCode,
            httpResponse.RequestMessage.ThrowIfNull().RequestUri.ThrowIfNull(),
            content
        );
    }
}
