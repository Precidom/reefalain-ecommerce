using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Payments.Tabby.Domain;
using Nop.Plugin.Payments.Tabby.Models;
using Nop.Plugin.Payments.Tabby.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Payments.Tabby.Controllers;

[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
[ValidateIpAddress]
[AuthorizeAdmin]
public class TabbyController : BasePluginController
{
    #region Fields

    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly ISettingService _settingService;
    private readonly IStoreContext _storeContext;
    private readonly IWebHelper _webHelper;
    private readonly TabbyService _tabbyService;

    #endregion

    #region Ctor

    public TabbyController(ILocalizationService localizationService,
        INotificationService notificationService,
        ISettingService settingService,
        IStoreContext storeContext,
        IWebHelper webHelper,
        TabbyService tabbyService)
    {
        _localizationService = localizationService;
        _notificationService = notificationService;
        _settingService = settingService;
        _storeContext = storeContext;
        _webHelper = webHelper;
        _tabbyService = tabbyService;
    }

    #endregion

    #region Methods

    public async Task<IActionResult> Configure()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<TabbySettings>(storeScope);

        var model = new ConfigurationModel
        {
            UseSandbox = settings.UseSandbox,
            ApiRegionId = (int)settings.ApiRegion,
            PublicKey = settings.PublicKey,
            SecretKey = settings.SecretKey,
            MerchantCode = settings.MerchantCode,
            CaptureTypeId = (int)settings.CaptureType,
            UseWebhooks = settings.UseWebhooks,
            WebhookUrl = $"{_webHelper.GetStoreLocation()}Plugins/Tabby/Webhook",
            RequestTimeout = settings.RequestTimeout > 0 ? settings.RequestTimeout : TabbyDefaults.RequestTimeout,
            AdditionalLogging = settings.AdditionalLogging,
            ActiveStoreScopeConfiguration = storeScope,
            IsConfigured = TabbyService.IsConfigured(settings)
        };

        model.CaptureTypeValues.Add(new()
        {
            Text = await _localizationService.GetLocalizedEnumAsync(CaptureType.Automatic),
            Value = ((int)CaptureType.Automatic).ToString()
        });
        model.CaptureTypeValues.Add(new()
        {
            Text = await _localizationService.GetLocalizedEnumAsync(CaptureType.Manual),
            Value = ((int)CaptureType.Manual).ToString()
        });

        model.ApiRegionValues.Add(new()
        {
            Text = await _localizationService.GetLocalizedEnumAsync(ApiRegion.Gulf),
            Value = ((int)ApiRegion.Gulf).ToString()
        });
        model.ApiRegionValues.Add(new()
        {
            Text = await _localizationService.GetLocalizedEnumAsync(ApiRegion.Ksa),
            Value = ((int)ApiRegion.Ksa).ToString()
        });

        if (storeScope > 0)
        {
            model.UseSandbox_OverrideForStore = await _settingService.SettingExistsAsync(settings, setting => setting.UseSandbox, storeScope);
            model.ApiRegionId_OverrideForStore = await _settingService.SettingExistsAsync(settings, setting => setting.ApiRegion, storeScope);
            model.PublicKey_OverrideForStore = await _settingService.SettingExistsAsync(settings, setting => setting.PublicKey, storeScope);
            model.SecretKey_OverrideForStore = await _settingService.SettingExistsAsync(settings, setting => setting.SecretKey, storeScope);
            model.MerchantCode_OverrideForStore = await _settingService.SettingExistsAsync(settings, setting => setting.MerchantCode, storeScope);
            model.CaptureTypeId_OverrideForStore = await _settingService.SettingExistsAsync(settings, setting => setting.CaptureType, storeScope);
            model.UseWebhooks_OverrideForStore = await _settingService.SettingExistsAsync(settings, setting => setting.UseWebhooks, storeScope);
            model.RequestTimeout_OverrideForStore = await _settingService.SettingExistsAsync(settings, setting => setting.RequestTimeout, storeScope);
            model.AdditionalLogging_OverrideForStore = await _settingService.SettingExistsAsync(settings, setting => setting.AdditionalLogging, storeScope);
        }

        return View("~/Plugins/Payments.Tabby/Views/Admin/Configure.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        if (!ModelState.IsValid)
            return await Configure();

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<TabbySettings>(storeScope);

        settings.UseSandbox = model.UseSandbox;
        settings.ApiRegion = (ApiRegion)model.ApiRegionId;
        settings.PublicKey = model.PublicKey;
        settings.SecretKey = model.SecretKey;
        settings.MerchantCode = model.MerchantCode;
        settings.CaptureType = (CaptureType)model.CaptureTypeId;
        settings.UseWebhooks = model.UseWebhooks;
        settings.RequestTimeout = model.RequestTimeout;
        settings.AdditionalLogging = model.AdditionalLogging;

        //for every setting: save a store-specific override when requested (or there's no store scope selected),
        //otherwise remove any existing store-specific override so the shared (store 0) value applies again
        async Task saveAsync<T>(System.Linq.Expressions.Expression<Func<TabbySettings, T>> keySelector, bool overrideForStore)
        {
            if (overrideForStore || storeScope == 0)
                await _settingService.SaveSettingAsync(settings, keySelector, storeScope, false);
            else if (storeScope > 0)
                await _settingService.DeleteSettingAsync(settings, keySelector, storeScope);
        }

        await saveAsync(x => x.UseSandbox, model.UseSandbox_OverrideForStore);
        await saveAsync(x => x.ApiRegion, model.ApiRegionId_OverrideForStore);
        await saveAsync(x => x.PublicKey, model.PublicKey_OverrideForStore);
        await saveAsync(x => x.SecretKey, model.SecretKey_OverrideForStore);
        await saveAsync(x => x.MerchantCode, model.MerchantCode_OverrideForStore);
        await saveAsync(x => x.CaptureType, model.CaptureTypeId_OverrideForStore);
        await saveAsync(x => x.UseWebhooks, model.UseWebhooks_OverrideForStore);
        await saveAsync(x => x.RequestTimeout, model.RequestTimeout_OverrideForStore);
        await saveAsync(x => x.AdditionalLogging, model.AdditionalLogging_OverrideForStore);

        await _settingService.ClearCacheAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await Configure();
    }

    [HttpPost]
    public async Task<IActionResult> RegisterWebhook()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<TabbySettings>(storeScope);

        if (!TabbyService.IsConfigured(settings))
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugins.Payments.Tabby.Credentials.NotConfigured"));
            return await Configure();
        }

        if (string.IsNullOrEmpty(settings.WebhookSecret))
            settings.WebhookSecret = Guid.NewGuid().ToString("N");

        var webhookUrl = $"{_webHelper.GetStoreLocation()}Plugins/Tabby/Webhook";
        var (webhookId, error) = await _tabbyService.RegisterWebhookAsync(settings, webhookUrl);

        if (!string.IsNullOrEmpty(error))
        {
            _notificationService.ErrorNotification(string.Format(
                await _localizationService.GetResourceAsync("Plugins.Payments.Tabby.Webhook.Error"), error));
            return await Configure();
        }

        settings.WebhookId = webhookId;
        await _settingService.SaveSettingAsync(settings, setting => setting.WebhookId, storeScope, false);
        await _settingService.SaveSettingAsync(settings, setting => setting.WebhookSecret, storeScope, false);
        await _settingService.ClearCacheAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugins.Payments.Tabby.Webhook.Registered"));

        return await Configure();
    }

    #endregion
}
