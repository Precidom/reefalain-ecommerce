namespace Nop.Plugin.Payments.Tabby.Domain;

/// <summary>
/// Represents a capture type
/// </summary>
public enum CaptureType
{
    /// <summary>
    /// Payment is captured automatically by Tabby right after authorization (this is configured on the Tabby merchant dashboard side)
    /// </summary>
    Automatic = 0,

    /// <summary>
    /// Payment is only authorized; the store owner captures it manually (fully or partially) from the order details page
    /// </summary>
    Manual = 1
}
