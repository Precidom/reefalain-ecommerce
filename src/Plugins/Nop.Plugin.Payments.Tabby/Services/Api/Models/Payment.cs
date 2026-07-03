using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents a capture record attached to a payment
/// </summary>
public partial class PaymentCapture
{
    [JsonProperty("id")]
    public string Id { get; set; }

    [JsonProperty("amount")]
    public string Amount { get; set; }

    [JsonProperty("reference_id", NullValueHandling = NullValueHandling.Ignore)]
    public string ReferenceId { get; set; }

    [JsonProperty("created_at", NullValueHandling = NullValueHandling.Ignore)]
    public string CreatedAt { get; set; }
}

/// <summary>
/// Represents a refund record attached to a payment
/// </summary>
public partial class PaymentRefund
{
    [JsonProperty("id")]
    public string Id { get; set; }

    [JsonProperty("amount")]
    public string Amount { get; set; }

    [JsonProperty("reference_id", NullValueHandling = NullValueHandling.Ignore)]
    public string ReferenceId { get; set; }

    [JsonProperty("created_at", NullValueHandling = NullValueHandling.Ignore)]
    public string CreatedAt { get; set; }
}

/// <summary>
/// Represents a Tabby payment resource, as returned by the Retrieve payment endpoint (GET /payments/{id})
/// and as delivered in the body of webhook notifications
/// </summary>
public partial class Payment
{
    /// <summary>
    /// Gets or sets the unique identifier of the payment (UUID)
    /// </summary>
    [JsonProperty("id")]
    public string Id { get; set; }

    [JsonProperty("created_at", NullValueHandling = NullValueHandling.Ignore)]
    public string CreatedAt { get; set; }

    [JsonProperty("expires_at", NullValueHandling = NullValueHandling.Ignore)]
    public string ExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets the payment status: CREATED, AUTHORIZED, CLOSED, REJECTED or EXPIRED
    /// </summary>
    [JsonProperty("status")]
    public string Status { get; set; }

    [JsonProperty("is_test", NullValueHandling = NullValueHandling.Ignore)]
    public bool? IsTest { get; set; }

    [JsonProperty("amount")]
    public string Amount { get; set; }

    [JsonProperty("currency")]
    public string Currency { get; set; }

    [JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
    public string Description { get; set; }

    [JsonProperty("buyer", NullValueHandling = NullValueHandling.Ignore)]
    public Buyer Buyer { get; set; }

    [JsonProperty("order", NullValueHandling = NullValueHandling.Ignore)]
    public TabbyOrder Order { get; set; }

    [JsonProperty("captures", NullValueHandling = NullValueHandling.Ignore)]
    public List<PaymentCapture> Captures { get; set; } = new();

    [JsonProperty("refunds", NullValueHandling = NullValueHandling.Ignore)]
    public List<PaymentRefund> Refunds { get; set; } = new();

    [JsonProperty("rejection_reason", NullValueHandling = NullValueHandling.Ignore)]
    public string RejectionReason { get; set; }
}
