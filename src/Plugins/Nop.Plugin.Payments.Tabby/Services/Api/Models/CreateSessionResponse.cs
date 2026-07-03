using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents a single available payment product returned in the checkout session response
/// (e.g. "installments" - Pay in 4 / "pay_by_link")
/// </summary>
public partial class AvailableProduct
{
    [JsonProperty("type")]
    public string Type { get; set; }

    [JsonProperty("web_url")]
    public string WebUrl { get; set; }

    [JsonProperty("rejection_reason", NullValueHandling = NullValueHandling.Ignore)]
    public string RejectionReason { get; set; }
}

/// <summary>
/// Represents the "configuration.available_products" object
/// </summary>
public partial class AvailableProducts
{
    [JsonProperty("installments", NullValueHandling = NullValueHandling.Ignore)]
    public List<AvailableProduct> Installments { get; set; } = new();

    [JsonProperty("pay_by_link", NullValueHandling = NullValueHandling.Ignore)]
    public List<AvailableProduct> PayByLink { get; set; } = new();
}

/// <summary>
/// Represents the "configuration" object of a checkout session response
/// </summary>
public partial class SessionConfiguration
{
    [JsonProperty("available_products")]
    public AvailableProducts AvailableProducts { get; set; }
}

/// <summary>
/// Represents a response of the create checkout session request (POST /checkout)
/// </summary>
public partial class CreateSessionResponse
{
    /// <summary>
    /// Gets or sets the session identifier
    /// </summary>
    [JsonProperty("id")]
    public string Id { get; set; }

    /// <summary>
    /// Gets or sets the session status ("created" or "rejected")
    /// </summary>
    [JsonProperty("status")]
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the underlying payment (same value the webhook/GetPayment calls reference)
    /// </summary>
    [JsonProperty("payment")]
    public Payment Payment { get; set; }

    [JsonProperty("configuration", NullValueHandling = NullValueHandling.Ignore)]
    public SessionConfiguration Configuration { get; set; }

    [JsonProperty("rejection_reason", NullValueHandling = NullValueHandling.Ignore)]
    public string RejectionReason { get; set; }

    /// <summary>
    /// Gets the URL the customer should be redirected to in order to complete the payment on the Tabby hosted page.
    /// Prefers the "installments" product, falls back to "pay_by_link"
    /// </summary>
    [JsonIgnore]
    public string RedirectUrl =>
        Configuration?.AvailableProducts?.Installments?.FirstOrDefault()?.WebUrl
        ?? Configuration?.AvailableProducts?.PayByLink?.FirstOrDefault()?.WebUrl;
}
