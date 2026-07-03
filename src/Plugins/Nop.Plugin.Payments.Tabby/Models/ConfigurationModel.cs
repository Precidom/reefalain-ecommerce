using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Payments.Tabby.Models;

/// <summary>
/// Represents the plugin configuration model
/// </summary>
public record ConfigurationModel : BaseNopModel, ISettingsModel
{
    #region Ctor

    public ConfigurationModel()
    {
        CaptureTypeValues = new List<SelectListItem>();
        ApiRegionValues = new List<SelectListItem>();
    }

    #endregion

    #region Properties

    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugins.Payments.Tabby.Fields.UseSandbox")]
    public bool UseSandbox { get; set; }
    public bool UseSandbox_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.Tabby.Fields.ApiRegion")]
    public int ApiRegionId { get; set; }
    public bool ApiRegionId_OverrideForStore { get; set; }
    public IList<SelectListItem> ApiRegionValues { get; set; }

    [NopResourceDisplayName("Plugins.Payments.Tabby.Fields.PublicKey")]
    public string PublicKey { get; set; }
    public bool PublicKey_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.Tabby.Fields.SecretKey")]
    public string SecretKey { get; set; }
    public bool SecretKey_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.Tabby.Fields.MerchantCode")]
    public string MerchantCode { get; set; }
    public bool MerchantCode_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.Tabby.Fields.CaptureType")]
    public int CaptureTypeId { get; set; }
    public bool CaptureTypeId_OverrideForStore { get; set; }
    public IList<SelectListItem> CaptureTypeValues { get; set; }

    [NopResourceDisplayName("Plugins.Payments.Tabby.Fields.UseWebhooks")]
    public bool UseWebhooks { get; set; }
    public bool UseWebhooks_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.Tabby.Fields.WebhookUrl")]
    public string WebhookUrl { get; set; }

    [NopResourceDisplayName("Plugins.Payments.Tabby.Fields.RequestTimeout")]
    public int RequestTimeout { get; set; }
    public bool RequestTimeout_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Payments.Tabby.Fields.AdditionalLogging")]
    public bool AdditionalLogging { get; set; }
    public bool AdditionalLogging_OverrideForStore { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the plugin has the minimum settings required to call the Tabby API
    /// </summary>
    public bool IsConfigured { get; set; }

    #endregion
}
