namespace Nop.Plugin.Payments.Tabby.Domain;

/// <summary>
/// Represents the Tabby API region. Tabby uses region-specific API hosts; requests must be sent
/// to the host matching the merchant's operating country (see https://docs.tabby.ai/api-reference/overview)
/// </summary>
public enum ApiRegion
{
    /// <summary>
    /// UAE / Kuwait (and other Gulf markets served from the same host) - https://api.tabby.ai
    /// </summary>
    Gulf = 0,

    /// <summary>
    /// Saudi Arabia (KSA) - https://api.tabby.sa
    /// </summary>
    Ksa = 1
}
