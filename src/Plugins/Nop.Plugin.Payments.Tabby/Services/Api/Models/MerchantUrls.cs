using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents the URLs Tabby redirects the customer to after the hosted checkout page
/// </summary>
public partial class MerchantUrls
{
    [JsonProperty("success")]
    public string Success { get; set; }

    [JsonProperty("cancel")]
    public string Cancel { get; set; }

    [JsonProperty("failure")]
    public string Failure { get; set; }
}
