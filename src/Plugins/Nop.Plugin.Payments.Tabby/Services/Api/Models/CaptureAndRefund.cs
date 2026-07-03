using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents a request to capture a payment (POST /payments/{id}/captures)
/// </summary>
public partial class CaptureRequest
{
    [JsonProperty("amount")]
    public string Amount { get; set; }

    [JsonProperty("reference_id", NullValueHandling = NullValueHandling.Ignore)]
    public string ReferenceId { get; set; }

    [JsonProperty("tax_amount", NullValueHandling = NullValueHandling.Ignore)]
    public string TaxAmount { get; set; }

    [JsonProperty("shipping_amount", NullValueHandling = NullValueHandling.Ignore)]
    public string ShippingAmount { get; set; }

    [JsonProperty("discount_amount", NullValueHandling = NullValueHandling.Ignore)]
    public string DiscountAmount { get; set; }

    [JsonProperty("items", NullValueHandling = NullValueHandling.Ignore)]
    public List<OrderItem> Items { get; set; }
}

/// <summary>
/// Represents a response of the capture / refund / close requests
/// </summary>
public partial class ActionResponse
{
    [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
    public string Id { get; set; }

    [JsonProperty("action_id", NullValueHandling = NullValueHandling.Ignore)]
    public string ActionId { get; set; }

    [JsonProperty("amount", NullValueHandling = NullValueHandling.Ignore)]
    public string Amount { get; set; }

    [JsonProperty("status", NullValueHandling = NullValueHandling.Ignore)]
    public string Status { get; set; }
}

/// <summary>
/// Represents a request to refund a payment (POST /payments/{id}/refunds)
/// </summary>
public partial class RefundRequest
{
    [JsonProperty("amount")]
    public string Amount { get; set; }

    [JsonProperty("reference_id", NullValueHandling = NullValueHandling.Ignore)]
    public string ReferenceId { get; set; }

    [JsonProperty("items", NullValueHandling = NullValueHandling.Ignore)]
    public List<OrderItem> Items { get; set; }

    [JsonProperty("comment", NullValueHandling = NullValueHandling.Ignore)]
    public string Comment { get; set; }
}
