using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents the "payment" object of a create checkout session request
/// </summary>
public partial class PaymentPayload
{
    [JsonProperty("amount")]
    public string Amount { get; set; }

    [JsonProperty("currency")]
    public string Currency { get; set; }

    [JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
    public string Description { get; set; }

    [JsonProperty("buyer")]
    public Buyer Buyer { get; set; }

    [JsonProperty("buyer_history", NullValueHandling = NullValueHandling.Ignore)]
    public BuyerHistory BuyerHistory { get; set; }

    [JsonProperty("shipping_address", NullValueHandling = NullValueHandling.Ignore)]
    public ShippingAddress ShippingAddress { get; set; }

    [JsonProperty("order")]
    public TabbyOrder Order { get; set; }

    [JsonProperty("meta", NullValueHandling = NullValueHandling.Ignore)]
    public Dictionary<string, string> Meta { get; set; }
}
