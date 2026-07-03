using Newtonsoft.Json;

namespace Nop.Plugin.Payments.Tabby.Services.Api.Models;

/// <summary>
/// Represents buyer details
/// </summary>
public partial class Buyer
{
    [JsonProperty("phone")]
    public string Phone { get; set; }

    [JsonProperty("email")]
    public string Email { get; set; }

    [JsonProperty("name")]
    public string Name { get; set; }

    [JsonProperty("dob", NullValueHandling = NullValueHandling.Ignore)]
    public string DateOfBirth { get; set; }
}
