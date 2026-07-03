using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents a shipping address
/// </summary>
public partial class ShippingAddress
{
    [JsonProperty("city")]
    public string City { get; set; }

    [JsonProperty("address")]
    public string Address { get; set; }

    [JsonProperty("zip")]
    public string Zip { get; set; }
}
