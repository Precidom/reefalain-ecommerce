using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using Nop.Plugin.Payments.Tabby.Services.Api.Models;

namespace Nop.Plugin.Payments.Tabby.Services;

/// <summary>
/// Represents the HTTP client used to request the Tabby API
/// </summary>
public class TabbyHttpClient
{
    #region Fields

    private readonly HttpClient _httpClient;

    #endregion

    #region Ctor

    public TabbyHttpClient(HttpClient httpClient)
    {
        httpClient.Timeout = TimeSpan.FromSeconds(TabbyDefaults.RequestTimeout);
        httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("nopCommerce-Tabby-Plugin/1.0");

        _httpClient = httpClient;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Send a request to the Tabby API and deserialize the response
    /// </summary>
    private async Task<(TResponse Response, string Error)> SendAsync<TResponse>(HttpMethod method, string baseUrl,
        string path, string bearerToken, object body = null) where TResponse : class
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(method, new Uri(new Uri(baseUrl), path));
            requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

            if (body != null)
            {
                var json = JsonConvert.SerializeObject(body, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                requestMessage.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            using var response = await _httpClient.SendAsync(requestMessage);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                //try to extract a meaningful error message from the response body, otherwise fall back to the status code
                var errorMessage = responseContent;
                try
                {
                    var errorObject = JsonConvert.DeserializeObject<Dictionary<string, object>>(responseContent);
                    if (errorObject != null && errorObject.TryGetValue("error", out var error))
                        errorMessage = error?.ToString();
                    else if (errorObject != null && errorObject.TryGetValue("message", out var message))
                        errorMessage = message?.ToString();
                }
                catch
                {
                    //ignore deserialization issues, use the raw response content instead
                }

                return (null, $"Tabby API request failed ({(int)response.StatusCode} {response.StatusCode}): {errorMessage}");
            }

            if (string.IsNullOrWhiteSpace(responseContent))
                return (default, null);

            var result = JsonConvert.DeserializeObject<TResponse>(responseContent);

            return (result, null);
        }
        catch (Exception exception)
        {
            return (null, $"Tabby API request failed: {exception.Message}");
        }
    }

    #endregion

    #region Methods

    /// <summary>
    /// Create a checkout session
    /// </summary>
    public Task<(CreateSessionResponse Response, string Error)> CreateSessionAsync(CreateSessionRequest request, string publicKey, string baseUrl)
    {
        return SendAsync<CreateSessionResponse>(HttpMethod.Post, baseUrl, "checkout", publicKey, request);
    }

    /// <summary>
    /// Retrieve payment details
    /// </summary>
    public Task<(Payment Response, string Error)> GetPaymentAsync(string paymentId, string secretKey, string baseUrl)
    {
        return SendAsync<Payment>(HttpMethod.Get, baseUrl, $"payments/{Uri.EscapeDataString(paymentId)}", secretKey);
    }

    /// <summary>
    /// Capture a payment (fully or partially)
    /// </summary>
    public Task<(ActionResponse Response, string Error)> CapturePaymentAsync(string paymentId, CaptureRequest request, string secretKey, string baseUrl)
    {
        return SendAsync<ActionResponse>(HttpMethod.Post, baseUrl, $"payments/{Uri.EscapeDataString(paymentId)}/captures", secretKey, request);
    }

    /// <summary>
    /// Refund a (captured) payment
    /// </summary>
    public Task<(ActionResponse Response, string Error)> RefundPaymentAsync(string paymentId, RefundRequest request, string secretKey, string baseUrl)
    {
        return SendAsync<ActionResponse>(HttpMethod.Post, baseUrl, $"payments/{Uri.EscapeDataString(paymentId)}/refunds", secretKey, request);
    }

    /// <summary>
    /// Close (void) a payment that has been authorized but not yet captured
    /// </summary>
    public Task<(ActionResponse Response, string Error)> ClosePaymentAsync(string paymentId, string secretKey, string baseUrl)
    {
        return SendAsync<ActionResponse>(HttpMethod.Post, baseUrl, $"payments/{Uri.EscapeDataString(paymentId)}/close", secretKey);
    }

    /// <summary>
    /// Register a webhook endpoint
    /// </summary>
    public Task<(RegisterWebhookResponse Response, string Error)> RegisterWebhookAsync(RegisterWebhookRequest request, string secretKey, string webhookBaseUrl)
    {
        return SendAsync<RegisterWebhookResponse>(HttpMethod.Post, webhookBaseUrl, "webhooks", secretKey, request);
    }

    /// <summary>
    /// Delete a previously registered webhook endpoint
    /// </summary>
    public Task<(object Response, string Error)> DeleteWebhookAsync(string webhookId, string secretKey, string webhookBaseUrl)
    {
        return SendAsync<object>(HttpMethod.Delete, webhookBaseUrl, $"webhooks/{Uri.EscapeDataString(webhookId)}", secretKey);
    }

    #endregion
}
