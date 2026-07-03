using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents buyer history details (helps Tabby's risk assessment and improves acceptance rate)
/// </summary>
public partial class BuyerHistory
{
    [JsonProperty("registered_since")]
    public string RegisteredSince { get; set; }

    [JsonProperty("loyalty_level")]
    public int LoyaltyLevel { get; set; }

    [JsonProperty("wishlist_count", NullValueHandling = NullValueHandling.Ignore)]
    public int? WishlistCount { get; set; }

    [JsonProperty("is_social_networks_connected", NullValueHandling = NullValueHandling.Ignore)]
    public bool? IsSocialNetworksConnected { get; set; }

    [JsonProperty("is_phone_number_verified", NullValueHandling = NullValueHandling.Ignore)]
    public bool? IsPhoneNumberVerified { get; set; }

    [JsonProperty("is_email_verified", NullValueHandling = NullValueHandling.Ignore)]
    public bool? IsEmailVerified { get; set; }
}
