using System.Text.Json.Nodes;
using QueryCat.Backend.Core;
using RestSharp;

namespace QueryCat.Plugins.Tempo.Utils;

/// <summary>
/// Extensions for <see cref="RestResponse" />.
/// </summary>
internal static class RestResponseExtensions
{
    /// <summary>
    /// Converts JSON response into <see cref="JsonNode" />.
    /// </summary>
    /// <param name="response">RestSharp response.</param>
    /// <returns>Instance of <see cref="JsonNode" />.</returns>
    internal static JsonNode ToJson(this RestResponse response)
    {
        response.EnsureSuccess();
        if (string.IsNullOrEmpty(response.Content))
        {
            throw new QueryCatException("Empty response from Tempo.");
        }
        return JsonNode.Parse(response.Content)
            ?? throw new QueryCatException("Empty response from Tempo.");
    }

    /// <summary>
    /// Throw an exception if the response is not successful.
    /// </summary>
    /// <param name="response">RestSharp response.</param>
    internal static void EnsureSuccess(this RestResponse response)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new QueryCatException(
                $"Tempo request failed: {(int)response.StatusCode} {response.StatusCode}. {response.Content}");
        }
    }
}
