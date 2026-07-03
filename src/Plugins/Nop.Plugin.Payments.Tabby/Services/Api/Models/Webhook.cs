using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents the custom header Tabby will send back with every webhook call so the receiver can validate it
/// </summary>
public partial class WebhookHeader
{
    [JsonProperty("title")]
    public string Title { get; set; }

    [JsonProperty("value")]
    public string Value { get; set; }
}

/// <summary>
/// Represents a request to register a webhook (POST https://api.tabby.ai/api/v1/webhooks)
/// </summary>
public partial class RegisterWebhookRequest
{
    [JsonProperty("url")]
    public string Url { get; set; }

    [JsonProperty("is_test")]
    public bool IsTest { get; set; }

    [JsonProperty("header")]
    public WebhookHeader Header { get; set; }
}

/// <summary>
/// Represents a response of the register webhook request
/// </summary>
public partial class RegisterWebhookResponse
{
    [JsonProperty("id")]
    public string Id { get; set; }

    [JsonProperty("url", NullValueHandling = NullValueHandling.Ignore)]
    public string Url { get; set; }

    [JsonProperty("is_test", NullValueHandling = NullValueHandling.Ignore)]
    public bool? IsTest { get; set; }
}
