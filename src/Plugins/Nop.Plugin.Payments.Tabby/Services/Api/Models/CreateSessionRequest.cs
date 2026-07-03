using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents a request to create a checkout session (POST /checkout)
/// </summary>
public partial class CreateSessionRequest
{
    [JsonProperty("payment")]
    public PaymentPayload Payment { get; set; }

    [JsonProperty("lang", NullValueHandling = NullValueHandling.Ignore)]
    public string Lang { get; set; }

    [JsonProperty("merchant_code")]
    public string MerchantCode { get; set; }

    [JsonProperty("merchant_urls")]
    public MerchantUrls MerchantUrls { get; set; }
}
