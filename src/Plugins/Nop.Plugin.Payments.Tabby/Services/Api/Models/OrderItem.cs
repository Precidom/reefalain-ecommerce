using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents an order (or capture/refund) line item
/// </summary>
public partial class OrderItem
{
    [JsonProperty("title")]
    public string Title { get; set; }

    [JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
    public string Description { get; set; }

    [JsonProperty("quantity")]
    public int Quantity { get; set; }

    [JsonProperty("unit_price")]
    public string UnitPrice { get; set; }

    [JsonProperty("discount_amount", NullValueHandling = NullValueHandling.Ignore)]
    public string DiscountAmount { get; set; }

    [JsonProperty("reference_id", NullValueHandling = NullValueHandling.Ignore)]
    public string ReferenceId { get; set; }

    [JsonProperty("image_url", NullValueHandling = NullValueHandling.Ignore)]
    public string ImageUrl { get; set; }

    [JsonProperty("product_url", NullValueHandling = NullValueHandling.Ignore)]
    public string ProductUrl { get; set; }

    [JsonProperty("category", NullValueHandling = NullValueHandling.Ignore)]
    public string Category { get; set; }

    [JsonProperty("is_refundable", NullValueHandling = NullValueHandling.Ignore)]
    public bool? IsRefundable { get; set; }
}
