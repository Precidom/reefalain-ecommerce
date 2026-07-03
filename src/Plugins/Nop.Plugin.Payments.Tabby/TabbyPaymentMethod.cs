using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.Tabby.Domain;
using Nop.Plugin.Payments.Tabby.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Web.Framework.Infrastructure;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Payments.Tabby;

/// <summary>
/// Represents the Tabby payment method
/// </summary>
public class TabbyPaymentMethod : BasePlugin, IPaymentMethod
{
    #region Fields

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILocalizationService _localizationService;
    private readonly INopUrlHelper _nopUrlHelper;
    private readonly ISettingService _settingService;
    private readonly IWebHelper _webHelper;
    private readonly IWorkContext _workContext;
    private readonly PaymentSettings _paymentSettings;
    private readonly TabbyService _tabbyService;
    private readonly TabbySettings _tabbySettings;

    #endregion

    #region Ctor

    public TabbyPaymentMethod(IHttpContextAccessor httpContextAccessor,
        ILocalizationService localizationService,
        INopUrlHelper nopUrlHelper,
        ISettingService settingService,
        IWebHelper webHelper,
        IWorkContext workContext,
        PaymentSettings paymentSettings,
        TabbyService tabbyService,
        TabbySettings tabbySettings)
    {
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _nopUrlHelper = nopUrlHelper;
        _settingService = settingService;
        _webHelper = webHelper;
        _workContext = workContext;
        _paymentSettings = paymentSettings;
        _tabbyService = tabbyService;
        _tabbySettings = tabbySettings;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Process a payment
    /// </summary>
    public Task<ProcessPaymentResult> ProcessPaymentAsync(ProcessPaymentRequest processPaymentRequest)
    {
        //nothing to do here, the order is created first, then the customer is redirected
        //to the Tabby hosted checkout page from PostProcessPaymentAsync
        return Task.FromResult(new ProcessPaymentResult());
    }

    /// <summary>
    /// Post process payment (used by payment gateways that require redirecting to a third-party URL)
    /// </summary>
    public async Task PostProcessPaymentAsync(PostProcessPaymentRequest postProcessPaymentRequest)
    {
        var order = postProcessPaymentRequest.Order;
        var protocol = _webHelper.GetCurrentRequestProtocol();

        var successUrl = _nopUrlHelper.RouteUrl(TabbyDefaults.Route.Success, new { orderGuid = order.OrderGuid }, protocol);
        var cancelUrl = _nopUrlHelper.RouteUrl(TabbyDefaults.Route.Cancel, new { orderGuid = order.OrderGuid }, protocol);
        var failureUrl = _nopUrlHelper.RouteUrl(TabbyDefaults.Route.Failure, new { orderGuid = order.OrderGuid }, protocol);

        var language = await _workContext.GetWorkingLanguageAsync();

        var (redirectUrl, _, error) = await _tabbyService.CreateCheckoutSessionAsync(_tabbySettings, order,
            successUrl, cancelUrl, failureUrl, language?.UniqueSeoCode);

        if (!string.IsNullOrEmpty(error) || string.IsNullOrEmpty(redirectUrl))
        {
            throw new NopException(!string.IsNullOrEmpty(error)
                ? error
                : "Tabby did not return a checkout URL");
        }

        _httpContextAccessor.HttpContext.Response.Redirect(redirectUrl);
    }

    /// <summary>
    /// Captures payment
    /// </summary>
    public async Task<CapturePaymentResult> CaptureAsync(CapturePaymentRequest capturePaymentRequest)
    {
        var (success, error) = await _tabbyService.CapturePaymentAsync(_tabbySettings, capturePaymentRequest.Order);
        if (!success)
            return new CapturePaymentResult { Errors = new[] { error } };

        return new CapturePaymentResult
        {
            CaptureTransactionId = await _tabbyService.GetOrderPaymentIdAsync(capturePaymentRequest.Order),
            NewPaymentStatus = PaymentStatus.Paid
        };
    }

    /// <summary>
    /// Voids a payment
    /// </summary>
    public async Task<VoidPaymentResult> VoidAsync(VoidPaymentRequest voidPaymentRequest)
    {
        var (success, error) = await _tabbyService.ClosePaymentAsync(_tabbySettings, voidPaymentRequest.Order);
        if (!success)
            return new VoidPaymentResult { Errors = new[] { error } };

        return new VoidPaymentResult { NewPaymentStatus = PaymentStatus.Voided };
    }

    /// <summary>
    /// Refunds a payment
    /// </summary>
    public async Task<RefundPaymentResult> RefundAsync(RefundPaymentRequest refundPaymentRequest)
    {
        var (success, error) = await _tabbyService.RefundPaymentAsync(_tabbySettings, refundPaymentRequest.Order, refundPaymentRequest.AmountToRefund);
        if (!success)
            return new RefundPaymentResult { Errors = new[] { error } };

        return new RefundPaymentResult
        {
            NewPaymentStatus = refundPaymentRequest.IsPartialRefund ? PaymentStatus.PartiallyRefunded : PaymentStatus.Refunded
        };
    }

    /// <summary>
    /// Process recurring payment - not supported by Tabby
    /// </summary>
    public Task<ProcessPaymentResult> ProcessRecurringPaymentAsync(ProcessPaymentRequest processPaymentRequest)
    {
        var result = new ProcessPaymentResult();
        result.AddError("Recurring payments are not supported by Tabby");
        return Task.FromResult(result);
    }

    /// <summary>
    /// Cancels a recurring payment - not supported by Tabby
    /// </summary>
    public Task<CancelRecurringPaymentResult> CancelRecurringPaymentAsync(CancelRecurringPaymentRequest cancelPaymentRequest)
    {
        var result = new CancelRecurringPaymentResult();
        result.AddError("Recurring payments are not supported by Tabby");
        return Task.FromResult(result);
    }

    /// <summary>
    /// Returns a value indicating whether payment method should be hidden during checkout
    /// </summary>
    public Task<bool> HidePaymentMethodAsync(IList<ShoppingCartItem> cart)
    {
        return Task.FromResult(!TabbyService.IsConfigured(_tabbySettings));
    }

    /// <summary>
    /// Gets additional handling fee
    /// </summary>
    public Task<decimal> GetAdditionalHandlingFeeAsync(IList<ShoppingCartItem> cart)
    {
        return Task.FromResult(decimal.Zero);
    }

    /// <summary>
    /// Gets a value indicating whether customers can complete a payment after the order is placed but not completed
    /// </summary>
    public Task<bool> CanRePostProcessPaymentAsync(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        //let the customer try again (e.g. they cancelled or the session expired) while the order is still pending
        return Task.FromResult(order.PaymentStatus == PaymentStatus.Pending);
    }

    /// <summary>
    /// Validate payment form - no extra fields are collected, Tabby uses a hosted page
    /// </summary>
    public Task<IList<string>> ValidatePaymentFormAsync(IFormCollection form)
    {
        return Task.FromResult<IList<string>>(new List<string>());
    }

    /// <summary>
    /// Get payment information
    /// </summary>
    public Task<ProcessPaymentRequest> GetPaymentInfoAsync(IFormCollection form)
    {
        return Task.FromResult(new ProcessPaymentRequest());
    }

    /// <summary>
    /// Gets a configuration page URL
    /// </summary>
    public override string GetConfigurationPageUrl()
    {
        return _nopUrlHelper.RouteUrl(TabbyDefaults.Route.Configuration);
    }

    /// <summary>
    /// Gets a type of a view component for displaying plugin in public store ("payment info" checkout step).
    /// Not used since <see cref="SkipPaymentInfo"/> is <c>true</c>
    /// </summary>
    public Type GetPublicViewComponent()
    {
        return null;
    }

    /// <summary>
    /// Install the plugin
    /// </summary>
    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new TabbySettings
        {
            UseSandbox = true,
            ApiRegion = Domain.ApiRegion.Gulf,
            CaptureType = CaptureType.Automatic,
            UseWebhooks = true,
            WebhookSecret = Guid.NewGuid().ToString("N"),
            RequestTimeout = TabbyDefaults.RequestTimeout
        });

        if (!_paymentSettings.ActivePaymentMethodSystemNames.Contains(TabbyDefaults.SystemName))
        {
            _paymentSettings.ActivePaymentMethodSystemNames.Add(TabbyDefaults.SystemName);
            await _settingService.SaveSettingAsync(_paymentSettings);
        }

        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Enums.Nop.Plugin.Payments.Tabby.Domain.CaptureType.Automatic"] = "Automatic (captured by Tabby right after authorization)",
            ["Enums.Nop.Plugin.Payments.Tabby.Domain.CaptureType.Manual"] = "Manual (captured by the store owner from the order details page)",
            ["Enums.Nop.Plugin.Payments.Tabby.Domain.ApiRegion.Gulf"] = "UAE / Kuwait (api.tabby.ai)",
            ["Enums.Nop.Plugin.Payments.Tabby.Domain.ApiRegion.Ksa"] = "Saudi Arabia - KSA (api.tabby.sa)",

            ["Plugins.Payments.Tabby.Configuration"] = "Configuration",
            ["Plugins.Payments.Tabby.Fields.UseSandbox"] = "Use sandbox (test) environment",
            ["Plugins.Payments.Tabby.Fields.UseSandbox.Hint"] = "Determine whether to use Tabby test API keys (pk_test_.../sk_test_...) for testing purposes.",
            ["Plugins.Payments.Tabby.Fields.ApiRegion"] = "API region",
            ["Plugins.Payments.Tabby.Fields.ApiRegion.Hint"] = "Choose the Tabby API host matching your merchant account's operating country.",
            ["Plugins.Payments.Tabby.Fields.PublicKey"] = "Public key",
            ["Plugins.Payments.Tabby.Fields.PublicKey.Hint"] = "Enter your Tabby public key (starts with pk_test_ or pk_live_). Used to create checkout sessions.",
            ["Plugins.Payments.Tabby.Fields.PublicKey.Required"] = "Public key is required",
            ["Plugins.Payments.Tabby.Fields.SecretKey"] = "Secret key",
            ["Plugins.Payments.Tabby.Fields.SecretKey.Hint"] = "Enter your Tabby secret key (starts with sk_test_ or sk_live_). Used for server-to-server calls (retrieve, capture, refund, close, webhooks). Keep this value confidential.",
            ["Plugins.Payments.Tabby.Fields.SecretKey.Required"] = "Secret key is required",
            ["Plugins.Payments.Tabby.Fields.MerchantCode"] = "Merchant code",
            ["Plugins.Payments.Tabby.Fields.MerchantCode.Hint"] = "Enter your Tabby merchant code, as shown on the Tabby merchant dashboard.",
            ["Plugins.Payments.Tabby.Fields.MerchantCode.Required"] = "Merchant code is required",
            ["Plugins.Payments.Tabby.Fields.CaptureType"] = "Capture type",
            ["Plugins.Payments.Tabby.Fields.CaptureType.Hint"] = "Choose whether payments are captured automatically by Tabby or manually by the store owner.",
            ["Plugins.Payments.Tabby.Fields.UseWebhooks"] = "Use webhooks",
            ["Plugins.Payments.Tabby.Fields.UseWebhooks.Hint"] = "Determine whether to register a webhook with Tabby so order statuses (authorized, closed, rejected, expired) are updated automatically.",
            ["Plugins.Payments.Tabby.Fields.WebhookUrl"] = "Webhook URL",
            ["Plugins.Payments.Tabby.Fields.WebhookUrl.Hint"] = "The URL registered with Tabby to receive payment status notifications. Your store must be publicly accessible over HTTPS for webhooks to work.",
            ["Plugins.Payments.Tabby.Fields.RequestTimeout"] = "Request timeout (seconds)",
            ["Plugins.Payments.Tabby.Fields.RequestTimeout.Hint"] = "Enter the period of time (in seconds) to wait before a request to Tabby times out.",
            ["Plugins.Payments.Tabby.Fields.AdditionalLogging"] = "Additional logging",
            ["Plugins.Payments.Tabby.Fields.AdditionalLogging.Hint"] = "Determine whether to log additional details (e.g. incoming webhook payloads) for troubleshooting purposes.",
            ["Plugins.Payments.Tabby.Webhook.RegisterButton"] = "(Re)register webhook",
            ["Plugins.Payments.Tabby.Webhook.Registered"] = "Webhook was successfully registered.",
            ["Plugins.Payments.Tabby.Webhook.Error"] = "Webhook could not be registered: {0}",
            ["Plugins.Payments.Tabby.Credentials.NotConfigured"] = "Public key, secret key and merchant code are required before a webhook can be registered.",
            ["Plugins.Payments.Tabby.PaymentMethodDescription"] = "Pay in installments with Tabby. No interest, no fees."
        });

        await base.InstallAsync();
    }

    /// <summary>
    /// Uninstall the plugin
    /// </summary>
    public override async Task UninstallAsync()
    {
        var error = await _tabbyService.DeleteWebhookAsync(_tabbySettings);
        //deletion errors are logged inside the service, we still proceed to remove the plugin settings

        if (_paymentSettings.ActivePaymentMethodSystemNames.Contains(TabbyDefaults.SystemName))
        {
            _paymentSettings.ActivePaymentMethodSystemNames.Remove(TabbyDefaults.SystemName);
            await _settingService.SaveSettingAsync(_paymentSettings);
        }

        await _settingService.DeleteSettingAsync<TabbySettings>();

        await _localizationService.DeleteLocaleResourcesAsync("Enums.Nop.Plugin.Payments.Tabby");
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Payments.Tabby");

        await base.UninstallAsync();
    }

    /// <summary>
    /// Gets a payment method description that will be displayed on checkout pages in the public store
    /// </summary>
    public async Task<string> GetPaymentMethodDescriptionAsync()
    {
        return await _localizationService.GetResourceAsync("Plugins.Payments.Tabby.PaymentMethodDescription");
    }

    #endregion

    #region Properties

    /// <summary>
    /// Gets a value indicating whether capture is supported
    /// </summary>
    public bool SupportCapture => true;

    /// <summary>
    /// Gets a value indicating whether void is supported
    /// </summary>
    public bool SupportVoid => true;

    /// <summary>
    /// Gets a value indicating whether refund is supported
    /// </summary>
    public bool SupportRefund => true;

    /// <summary>
    /// Gets a value indicating whether partial refund is supported
    /// </summary>
    public bool SupportPartiallyRefund => true;

    /// <summary>
    /// Gets a recurring payment type of payment method
    /// </summary>
    public RecurringPaymentType RecurringPaymentType => RecurringPaymentType.NotSupported;

    /// <summary>
    /// Gets a payment method type - Tabby requires redirecting the customer to a hosted checkout page
    /// </summary>
    public PaymentMethodType PaymentMethodType => PaymentMethodType.Redirection;

    /// <summary>
    /// Gets a value indicating whether we should display a payment information page for this plugin.
    /// Not needed, Tabby collects everything on its own hosted page
    /// </summary>
    public bool SkipPaymentInfo => true;

    #endregion
}
