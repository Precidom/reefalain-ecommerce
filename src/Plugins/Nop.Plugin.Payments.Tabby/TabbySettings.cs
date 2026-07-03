using Nop.Core.Configuration;
using Nop.Plugin.Payments.Tabby.Domain;

namespace Nop.Plugin.Payments.Tabby;

/// <summary>
/// Represents the plugin settings
/// </summary>
public class TabbySettings : ISettings
{
    /// <summary>
    /// Gets or sets a value indicating whether to use the sandbox (test) environment
    /// </summary>
    public bool UseSandbox { get; set; }

    /// <summary>
    /// Gets or sets the Tabby API region (determines which regional API host requests are sent to)
    /// </summary>
    public ApiRegion ApiRegion { get; set; }

    /// <summary>
    /// Gets or sets the Tabby public key (used to create checkout sessions)
    /// </summary>
    public string PublicKey { get; set; }

    /// <summary>
    /// Gets or sets the Tabby secret key (used for server-side calls: retrieve, capture, refund, close, webhooks)
    /// </summary>
    public string SecretKey { get; set; }

    /// <summary>
    /// Gets or sets the Tabby merchant code
    /// </summary>
    public string MerchantCode { get; set; }

    /// <summary>
    /// Gets or sets the capture type
    /// </summary>
    public CaptureType CaptureType { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to register/validate webhooks
    /// </summary>
    public bool UseWebhooks { get; set; }

    /// <summary>
    /// Gets or sets the secret value merchant registered with Tabby for the webhook header, used to validate
    /// that an incoming webhook request actually originates from Tabby
    /// </summary>
    public string WebhookSecret { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the registered webhook (returned by Tabby when registering)
    /// </summary>
    public string WebhookId { get; set; }

    /// <summary>
    /// Gets or sets a period (in seconds) before a request to Tabby times out
    /// </summary>
    public int RequestTimeout { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether additional (debug) logging is enabled
    /// </summary>
    public bool AdditionalLogging { get; set; }
}
