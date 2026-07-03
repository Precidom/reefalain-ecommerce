using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents order details sent as part of a checkout session / capture / refund request
/// </summary>
public partial class TabbyOrder
{
    [JsonProperty("reference_id")]
    public string ReferenceId { get; set; }

    [JsonProperty("items")]
    public List<OrderItem> Items { get; set; } = new();

    [JsonProperty("tax_amount", NullValueHandling = NullValueHandling.Ignore)]
    public string TaxAmount { get; set; }

    [JsonProperty("shipping_amount", NullValueHandling = NullValueHandling.Ignore)]
    public string ShippingAmount { get; set; }

    [JsonProperty("discount_amount", NullValueHandling = NullValueHandling.Ignore)]
    public string DiscountAmount { get; set; }

    [JsonProperty("updated_at", NullValueHandling = NullValueHandling.Ignore)]
    public string UpdatedAt { get; set; }
}
