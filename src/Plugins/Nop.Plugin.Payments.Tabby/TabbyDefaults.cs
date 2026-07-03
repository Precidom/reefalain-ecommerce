namespace Nop.Plugin.Payments.Tabby;

/// <summary>
/// Represents the plugin constants
/// </summary>
public class TabbyDefaults
{
    /// <summary>
    /// Gets the plugin system name
    /// </summary>
    public static string SystemName => "Payments.Tabby";

    /// <summary>
    /// Gets the name of the generic attribute used to store the Tabby payment (session) identifier on an order
    /// </summary>
    public static string PaymentIdAttribute => "TabbyPaymentId";

    /// <summary>
    /// Gets the base service URL for the given API region (production and sandbox share the same host;
    /// the environment is determined by whether test ("pk_test_"/"sk_test_") or live API keys are used).
    /// Tabby uses region-specific hosts: api.tabby.ai for UAE/Kuwait, api.tabby.sa for KSA.
    /// </summary>
    public static string GetServiceUrl(Domain.ApiRegion region) =>
        region == Domain.ApiRegion.Ksa ? "https://api.tabby.sa/api/v2/" : "https://api.tabby.ai/api/v2/";

    /// <summary>
    /// Gets the base URL used for webhook management endpoints (v1) for the given API region
    /// </summary>
    public static string GetWebhookManagementUrl(Domain.ApiRegion region) =>
        region == Domain.ApiRegion.Ksa ? "https://api.tabby.sa/api/v1/" : "https://api.tabby.ai/api/v1/";

    /// <summary>
    /// Gets a default period (in seconds) before a request to Tabby times out
    /// </summary>
    public static int RequestTimeout => 20;

    /// <summary>
    /// Gets the name of the custom header used to validate incoming webhook requests
    /// </summary>
    public static string WebhookHeaderName => "X-Webhook-Signature";

    /// <summary>
    /// Represents Tabby payment statuses (as returned by the Retrieve payment / webhook payload "status" field)
    /// </summary>
    public class PaymentStatus
    {
        public static string Created => "CREATED";
        public static string Authorized => "AUTHORIZED";
        public static string Closed => "CLOSED";
        public static string Rejected => "REJECTED";
        public static string Expired => "EXPIRED";
    }

    #region Route names

    /// <summary>
    /// Represents the route names
    /// </summary>
    public class Route
    {
        /// <summary>
        /// Gets the configuration route name
        /// </summary>
        public static string Configuration => "Plugin.Payments.Tabby.Configure";

        /// <summary>
        /// Gets the "customer redirected back from Tabby - success" route name
        /// </summary>
        public static string Success => "Plugin.Payments.Tabby.Success";

        /// <summary>
        /// Gets the "customer redirected back from Tabby - cancel" route name
        /// </summary>
        public static string Cancel => "Plugin.Payments.Tabby.Cancel";

        /// <summary>
        /// Gets the "customer redirected back from Tabby - failure" route name
        /// </summary>
        public static string Failure => "Plugin.Payments.Tabby.Failure";

        /// <summary>
        /// Gets the webhook route name
        /// </summary>
        public static string Webhook => "Plugin.Payments.Tabby.Webhook";
    }

    #endregion
}
