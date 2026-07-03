using System.Text;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Payments.Tabby.Services;
using Nop.Services.Configuration;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Web.Framework.Controllers;

namespace Nop.Plugin.Payments.Tabby.Controllers;

/// <summary>
/// Represents the public controller that handles the customer coming back from the Tabby hosted checkout page,
/// as well as asynchronous webhook notifications sent server-to-server by Tabby
/// </summary>
public class TabbyPublicController : BasePluginController
{
    #region Fields

    private readonly ILogger _logger;
    private readonly IOrderProcessingService _orderProcessingService;
    private readonly IOrderService _orderService;
    private readonly ISettingService _settingService;
    private readonly TabbyService _tabbyService;

    #endregion

    #region Ctor

    public TabbyPublicController(ILogger logger,
        IOrderProcessingService orderProcessingService,
        IOrderService orderService,
        ISettingService settingService,
        TabbyService tabbyService)
    {
        _logger = logger;
        _orderProcessingService = orderProcessingService;
        _orderService = orderService;
        _settingService = settingService;
        _tabbyService = tabbyService;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Mark the order paid/authorized based on the current Tabby payment status
    /// </summary>
    private async Task ApplyPaymentStatusAsync(Nop.Core.Domain.Orders.Order order, Services.Api.Models.Payment payment, TabbySettings settings)
    {
        if (payment is null)
            return;

        if (string.Equals(payment.Status, TabbyDefaults.PaymentStatus.Closed, StringComparison.OrdinalIgnoreCase))
        {
            //Tabby already captured the funds
            if (_orderProcessingService.CanMarkOrderAsPaid(order))
                await _orderProcessingService.MarkOrderAsPaidAsync(order);
        }
        else if (string.Equals(payment.Status, TabbyDefaults.PaymentStatus.Authorized, StringComparison.OrdinalIgnoreCase))
        {
            if (settings.CaptureType == Domain.CaptureType.Automatic)
            {
                //store owner wants payments captured automatically on our side right after authorization
                var (success, error) = await _tabbyService.CapturePaymentAsync(settings, order);
                if (success && _orderProcessingService.CanMarkOrderAsPaid(order))
                    await _orderProcessingService.MarkOrderAsPaidAsync(order);
                else if (!success)
                    await _orderService.InsertOrderNoteAsync(new()
                    {
                        OrderId = order.Id,
                        Note = $"Tabby: automatic capture failed - {error}",
                        DisplayToCustomer = false,
                        CreatedOnUtc = DateTime.UtcNow
                    });
            }
            else
            {
                //manual capture, the store owner will capture the payment later from the order details page
                order.PaymentStatusId = (int)PaymentStatus.Authorized;
                await _orderService.UpdateOrderAsync(order);
                await _orderService.InsertOrderNoteAsync(new()
                {
                    OrderId = order.Id,
                    Note = "Tabby: payment authorized, awaiting manual capture",
                    DisplayToCustomer = false,
                    CreatedOnUtc = DateTime.UtcNow
                });
                await _orderProcessingService.CheckOrderStatusAsync(order);
            }
        }
        else if (string.Equals(payment.Status, TabbyDefaults.PaymentStatus.Rejected, StringComparison.OrdinalIgnoreCase))
        {
            await _orderService.InsertOrderNoteAsync(new()
            {
                OrderId = order.Id,
                Note = $"Tabby: payment was rejected. Reason: {payment.RejectionReason}",
                DisplayToCustomer = false,
                CreatedOnUtc = DateTime.UtcNow
            });
        }
        else if (string.Equals(payment.Status, TabbyDefaults.PaymentStatus.Expired, StringComparison.OrdinalIgnoreCase))
        {
            await _orderService.InsertOrderNoteAsync(new()
            {
                OrderId = order.Id,
                Note = "Tabby: checkout session expired before the customer completed the payment",
                DisplayToCustomer = false,
                CreatedOnUtc = DateTime.UtcNow
            });
        }
    }

    #endregion

    #region Methods

    /// <summary>
    /// Customer is redirected here after successfully completing the payment on the Tabby hosted page
    /// </summary>
    public async Task<IActionResult> Success(Guid orderGuid)
    {
        var order = await _orderService.GetOrderByGuidAsync(orderGuid);
        if (order is null)
            return RedirectToRoute("Homepage");

        var settings = await _settingService.LoadSettingAsync<TabbySettings>(order.StoreId);
        var paymentId = await _tabbyService.GetOrderPaymentIdAsync(order);
        var (payment, error) = await _tabbyService.GetPaymentAsync(settings, paymentId);

        if (!string.IsNullOrEmpty(error))
            await _logger.ErrorAsync($"Tabby: could not verify payment status on return - {error}");
        else
            await ApplyPaymentStatusAsync(order, payment, settings);

        return RedirectToRoute("OrderDetails", new { orderId = order.Id });
    }

    /// <summary>
    /// Customer is redirected here after cancelling the payment on the Tabby hosted page
    /// </summary>
    public async Task<IActionResult> Cancel(Guid orderGuid)
    {
        var order = await _orderService.GetOrderByGuidAsync(orderGuid);
        if (order is null)
            return RedirectToRoute("Homepage");

        await _orderService.InsertOrderNoteAsync(new()
        {
            OrderId = order.Id,
            Note = "Tabby: the customer cancelled the checkout session",
            DisplayToCustomer = false,
            CreatedOnUtc = DateTime.UtcNow
        });

        return RedirectToRoute("OrderDetails", new { orderId = order.Id });
    }

    /// <summary>
    /// Customer is redirected here when the payment could not be completed on the Tabby hosted page
    /// </summary>
    public async Task<IActionResult> Failure(Guid orderGuid)
    {
        var order = await _orderService.GetOrderByGuidAsync(orderGuid);
        if (order is null)
            return RedirectToRoute("Homepage");

        await _orderService.InsertOrderNoteAsync(new()
        {
            OrderId = order.Id,
            Note = "Tabby: the payment could not be completed (rejected or failed)",
            DisplayToCustomer = false,
            CreatedOnUtc = DateTime.UtcNow
        });

        return RedirectToRoute("OrderDetails", new { orderId = order.Id });
    }

    /// <summary>
    /// Receives asynchronous payment status notifications sent server-to-server by Tabby
    /// </summary>
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook()
    {
        string rawBody;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
            rawBody = await reader.ReadToEndAsync();

        //webhooks aren't tied to a specific store, use the default (store 0) settings to validate/process them;
        //if you run a multi-store setup with different Tabby accounts per store, adjust this lookup accordingly
        var settings = await _settingService.LoadSettingAsync<TabbySettings>(0);

        if (settings.UseWebhooks && !string.IsNullOrEmpty(settings.WebhookSecret))
        {
            var signature = Request.Headers[TabbyDefaults.WebhookHeaderName].ToString();
            if (!string.Equals(signature, settings.WebhookSecret, StringComparison.Ordinal))
            {
                await _logger.ErrorAsync("Tabby: webhook signature validation failed");
                return Unauthorized();
            }
        }

        if (settings.AdditionalLogging)
            await _logger.InformationAsync($"Tabby: webhook payload received - {rawBody}");

        Services.Api.Models.Payment payment;
        try
        {
            payment = JsonConvert.DeserializeObject<Services.Api.Models.Payment>(rawBody);
        }
        catch (Exception exception)
        {
            await _logger.ErrorAsync("Tabby: could not parse webhook payload", exception);
            return BadRequest();
        }

        var referenceId = payment?.Order?.ReferenceId;
        if (string.IsNullOrEmpty(referenceId))
        {
            await _logger.ErrorAsync("Tabby: webhook payload did not contain an order reference id");
            return Ok();
        }

        var order = await _orderService.GetOrderByCustomOrderNumberAsync(referenceId);
        if (order is null)
        {
            await _logger.ErrorAsync($"Tabby: webhook could not find order with reference id '{referenceId}'");
            return Ok();
        }

        var storeSettings = await _settingService.LoadSettingAsync<TabbySettings>(order.StoreId);
        await ApplyPaymentStatusAsync(order, payment, storeSettings);

        //acknowledge quickly, Tabby considers anything outside the 2xx range a delivery failure and will retry
        return Ok();
    }

    #endregion
}
