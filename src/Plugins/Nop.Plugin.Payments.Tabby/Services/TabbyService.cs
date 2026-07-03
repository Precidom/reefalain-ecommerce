using System.Globalization;
using Nop.Core.Domain.Orders;
using ApiModels = Nop.Plugin.Payments.Tabby.Services.Api.Models;
using ApiOrderItem = Nop.Plugin.Payments.Tabby.Services.Api.Models.OrderItem;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Logging;
using Nop.Services.Orders;

namespace Nop.Plugin.Payments.Tabby.Services;

/// <summary>
/// Represents the Tabby service manager (maps nopCommerce data to Tabby API calls and back)
/// </summary>
public class TabbyService
{
    #region Fields

    private readonly IAddressService _addressService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly ILogger _logger;
    private readonly IOrderService _orderService;
    private readonly IProductService _productService;
    private readonly TabbyHttpClient _httpClient;

    /// <summary>
    /// Currencies that don't support decimal fractions smaller than 1/1000 (3 decimal places instead of the usual 2)
    /// </summary>
    private static readonly HashSet<string> ThreeDecimalCurrencies = new(StringComparer.OrdinalIgnoreCase) { "KWD", "BHD", "OMR" };

    #endregion

    #region Ctor

    public TabbyService(IAddressService addressService,
        IGenericAttributeService genericAttributeService,
        ILogger logger,
        IOrderService orderService,
        IProductService productService,
        TabbyHttpClient httpClient)
    {
        _addressService = addressService;
        _genericAttributeService = genericAttributeService;
        _logger = logger;
        _orderService = orderService;
        _productService = productService;
        _httpClient = httpClient;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Format a decimal amount the way Tabby expects it (culture-invariant, 2 or 3 decimal places depending on currency)
    /// </summary>
    public static string FormatAmount(decimal amount, string currencyCode)
    {
        var decimals = !string.IsNullOrEmpty(currencyCode) && ThreeDecimalCurrencies.Contains(currencyCode) ? 3 : 2;
        return amount.ToString($"F{decimals}", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Log an error and return the passed message, so that call sites can both log and return errors in one line
    /// </summary>
    private async Task<string> LogErrorAsync(string message, Exception exception = null)
    {
        await _logger.ErrorAsync($"Tabby error: {message}", exception);
        return message;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets a value indicating whether the plugin is configured (has the minimum settings required to call the API)
    /// </summary>
    public static bool IsConfigured(TabbySettings settings)
    {
        return !string.IsNullOrEmpty(settings?.PublicKey) &&
            !string.IsNullOrEmpty(settings?.SecretKey) &&
            !string.IsNullOrEmpty(settings?.MerchantCode);
    }

    /// <summary>
    /// Create a Tabby checkout session for the passed order and return the URL the customer should be redirected to
    /// </summary>
    public async Task<(string RedirectUrl, string PaymentId, string Error)> CreateCheckoutSessionAsync(TabbySettings settings,
        Order order, string successUrl, string cancelUrl, string failureUrl, string languageCode)
    {
        if (!IsConfigured(settings))
            return (null, null, await LogErrorAsync("Plugin is not configured"));

        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
        var items = new List<ApiOrderItem>();
        foreach (var orderItem in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            items.Add(new ApiOrderItem
            {
                Title = product?.Name ?? $"Product #{orderItem.ProductId}",
                Quantity = orderItem.Quantity,
                UnitPrice = FormatAmount(orderItem.UnitPriceInclTax, order.CustomerCurrencyCode),
                ReferenceId = product?.Sku,
                DiscountAmount = FormatAmount(orderItem.DiscountAmountInclTax, order.CustomerCurrencyCode)
            });
        }

        var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
        var shippingAddress = order.ShippingAddressId.HasValue
            ? await _addressService.GetAddressByIdAsync(order.ShippingAddressId.Value)
            : billingAddress;

        var request = new ApiModels.CreateSessionRequest
        {
            MerchantCode = settings.MerchantCode,
            Lang = string.IsNullOrEmpty(languageCode) ? "en" : languageCode,
            MerchantUrls = new ApiModels.MerchantUrls
            {
                Success = successUrl,
                Cancel = cancelUrl,
                Failure = failureUrl
            },
            Payment = new ApiModels.PaymentPayload
            {
                Amount = FormatAmount(order.OrderTotal, order.CustomerCurrencyCode),
                Currency = order.CustomerCurrencyCode,
                Description = $"Order #{order.CustomOrderNumber}",
                Buyer = new ApiModels.Buyer
                {
                    Email = billingAddress?.Email,
                    Name = $"{billingAddress?.FirstName} {billingAddress?.LastName}".Trim(),
                    Phone = billingAddress?.PhoneNumber
                },
                ShippingAddress = shippingAddress != null
                    ? new ApiModels.ShippingAddress
                    {
                        City = shippingAddress.City,
                        Address = $"{shippingAddress.Address1} {shippingAddress.Address2}".Trim(),
                        Zip = shippingAddress.ZipPostalCode
                    }
                    : null,
                Order = new ApiModels.TabbyOrder
                {
                    ReferenceId = order.CustomOrderNumber,
                    Items = items,
                    TaxAmount = FormatAmount(order.OrderTax, order.CustomerCurrencyCode),
                    ShippingAmount = FormatAmount(order.OrderShippingInclTax, order.CustomerCurrencyCode),
                    DiscountAmount = FormatAmount(order.OrderDiscount, order.CustomerCurrencyCode)
                },
                Meta = new Dictionary<string, string> { ["order_id"] = order.Id.ToString() }
            }
        };

        (ApiModels.CreateSessionResponse response, string error) = await _httpClient.CreateSessionAsync(request, settings.PublicKey, TabbyDefaults.GetServiceUrl(settings.ApiRegion));
        if (!string.IsNullOrEmpty(error))
            return (null, null, await LogErrorAsync(error));

        if (response is null)
            return (null, null, await LogErrorAsync("Empty response received from Tabby"));

        if (!string.Equals(response.Status, "created", StringComparison.OrdinalIgnoreCase))
            return (null, null, await LogErrorAsync($"Session was not created, status: {response.Status}, reason: {response.RejectionReason}"));

        var paymentId = response.Payment?.Id ?? response.Id;

        if (string.IsNullOrEmpty(response.RedirectUrl))
            return (null, paymentId, await LogErrorAsync("Tabby did not return a redirect URL for this session"));

        //persist the payment identifier on the order, we'll need it for status checks, capture, refund and void
        await _genericAttributeService.SaveAttributeAsync(order, TabbyDefaults.PaymentIdAttribute, paymentId);

        return (response.RedirectUrl, paymentId, null);
    }

    /// <summary>
    /// Gets the Tabby payment identifier previously stored on the order
    /// </summary>
    public async Task<string> GetOrderPaymentIdAsync(Order order)
    {
        return await _genericAttributeService.GetAttributeAsync<string>(order, TabbyDefaults.PaymentIdAttribute);
    }

    /// <summary>
    /// Retrieve the current status of a payment from Tabby
    /// </summary>
    public async Task<(ApiModels.Payment Payment, string Error)> GetPaymentAsync(TabbySettings settings, string paymentId)
    {
        if (string.IsNullOrEmpty(paymentId))
            return (null, await LogErrorAsync("Payment identifier is empty"));

        (ApiModels.Payment response, string error) = await _httpClient.GetPaymentAsync(paymentId, settings.SecretKey, TabbyDefaults.GetServiceUrl(settings.ApiRegion));
        if (!string.IsNullOrEmpty(error))
            return (null, await LogErrorAsync(error));

        return (response, null);
    }

    /// <summary>
    /// Capture a previously authorized payment (fully, or partially when <paramref name="amount"/> is specified)
    /// </summary>
    public async Task<(bool Success, string Error)> CapturePaymentAsync(TabbySettings settings, Order order, decimal? amount = null)
    {
        var paymentId = await GetOrderPaymentIdAsync(order);
        if (string.IsNullOrEmpty(paymentId))
            return (false, await LogErrorAsync("Order has no associated Tabby payment"));

        var captureAmount = amount ?? order.OrderTotal;

        var request = new ApiModels.CaptureRequest
        {
            Amount = FormatAmount(captureAmount, order.CustomerCurrencyCode),
            ReferenceId = $"capture-{order.CustomOrderNumber}-{DateTime.UtcNow:yyyyMMddHHmmss}"
        };

        (ApiModels.ActionResponse response, string error) = await _httpClient.CapturePaymentAsync(paymentId, request, settings.SecretKey, TabbyDefaults.GetServiceUrl(settings.ApiRegion));
        if (!string.IsNullOrEmpty(error))
            return (false, await LogErrorAsync(error));

        return (true, null);
    }

    /// <summary>
    /// Refund a captured payment (fully, or partially when <paramref name="amount"/> is specified)
    /// </summary>
    public async Task<(bool Success, string Error)> RefundPaymentAsync(TabbySettings settings, Order order, decimal? amount = null)
    {
        var paymentId = await GetOrderPaymentIdAsync(order);
        if (string.IsNullOrEmpty(paymentId))
            return (false, await LogErrorAsync("Order has no associated Tabby payment"));

        var refundAmount = amount ?? order.OrderTotal;

        var request = new ApiModels.RefundRequest
        {
            Amount = FormatAmount(refundAmount, order.CustomerCurrencyCode),
            ReferenceId = $"refund-{order.CustomOrderNumber}-{DateTime.UtcNow:yyyyMMddHHmmss}"
        };

        (ApiModels.ActionResponse response, string error) = await _httpClient.RefundPaymentAsync(paymentId, request, settings.SecretKey, TabbyDefaults.GetServiceUrl(settings.ApiRegion));
        if (!string.IsNullOrEmpty(error))
            return (false, await LogErrorAsync(error));

        return (true, null);
    }

    /// <summary>
    /// Close (void) a payment that has been authorized but not yet captured
    /// </summary>
    public async Task<(bool Success, string Error)> ClosePaymentAsync(TabbySettings settings, Order order)
    {
        var paymentId = await GetOrderPaymentIdAsync(order);
        if (string.IsNullOrEmpty(paymentId))
            return (false, await LogErrorAsync("Order has no associated Tabby payment"));

        (ApiModels.ActionResponse response, string error) = await _httpClient.ClosePaymentAsync(paymentId, settings.SecretKey, TabbyDefaults.GetServiceUrl(settings.ApiRegion));
        if (!string.IsNullOrEmpty(error))
            return (false, await LogErrorAsync(error));

        return (true, null);
    }

    /// <summary>
    /// Register a webhook endpoint with Tabby so order statuses can be updated asynchronously
    /// </summary>
    public async Task<(string WebhookId, string Error)> RegisterWebhookAsync(TabbySettings settings, string webhookUrl)
    {
        if (!IsConfigured(settings))
            return (null, await LogErrorAsync("Plugin is not configured"));

        var request = new ApiModels.RegisterWebhookRequest
        {
            Url = webhookUrl,
            IsTest = settings.UseSandbox,
            Header = new ApiModels.WebhookHeader
            {
                Title = TabbyDefaults.WebhookHeaderName,
                Value = settings.WebhookSecret
            }
        };

        (ApiModels.RegisterWebhookResponse response, string error) = await _httpClient.RegisterWebhookAsync(request, settings.SecretKey, TabbyDefaults.GetWebhookManagementUrl(settings.ApiRegion));
        if (!string.IsNullOrEmpty(error))
            return (null, await LogErrorAsync(error));

        return (response?.Id, null);
    }

    /// <summary>
    /// Delete a previously registered webhook
    /// </summary>
    public async Task<string> DeleteWebhookAsync(TabbySettings settings)
    {
        if (string.IsNullOrEmpty(settings?.WebhookId) || string.IsNullOrEmpty(settings?.SecretKey))
            return null;

        var (_, error) = await _httpClient.DeleteWebhookAsync(settings.WebhookId, settings.SecretKey, TabbyDefaults.GetWebhookManagementUrl(settings.ApiRegion));
        if (!string.IsNullOrEmpty(error))
            return await LogErrorAsync(error);

        return null;
    }

    #endregion
}
