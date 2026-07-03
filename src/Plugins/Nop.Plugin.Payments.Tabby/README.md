# Nop.Plugin.Payments.Tabby

A custom nopCommerce 4.90 payment plugin integrating **Tabby** (Buy Now, Pay Later), built following the
same structural conventions as the official `Nop.Plugin.Payments.PayPalCommerce` plugin.

## How it works

Tabby is a **redirect** style gateway: the customer is sent to a Tabby-hosted checkout page to complete
(and authenticate) the payment, then is redirected back to your store.

1. Customer selects "Tabby" at checkout → order is created with `PaymentStatus = Pending`.
2. `PostProcessPaymentAsync` calls `POST /checkout` to create a Tabby session and redirects the
   browser to the returned hosted-page URL.
3. Customer completes (or cancels) the payment on Tabby's page and is redirected back to one of:
   - `/Plugins/Tabby/Success/{orderGuid}`
   - `/Plugins/Tabby/Cancel/{orderGuid}`
   - `/Plugins/Tabby/Failure/{orderGuid}`
4. Tabby also calls `/Plugins/Tabby/Webhook` server-to-server whenever the payment status changes
   (`AUTHORIZED`, `CLOSED`, `REJECTED`, `EXPIRED`) — this is the authoritative source of truth, the
   `Success` return URL is a best-effort/faster path for the UI.
5. Depending on the **Capture type** setting:
   - **Automatic** — Tabby (or, right after authorization, this plugin) captures funds and the order
     is marked Paid immediately.
   - **Manual** — the order is marked `Authorized`; the store owner clicks **Capture** on the order
     details page whenever ready, which calls `POST /payments/{id}/captures`.

## Installation

1. Copy the `Nop.Plugin.Payments.Tabby` folder into `src/Presentation/Nop.Web/../Plugins/` of your
   nopCommerce 4.90 solution (i.e. next to `Nop.Plugin.Payments.PayPalCommerce`).
2. Add the project to the solution (`Nop.Plugin.Payments.Tabby.csproj`) and add a project reference
   from `Nop.Web` to it, exactly as it's already done for the other payment plugins.
3. Rebuild the solution — the plugin will be copied to `Presentation/Nop.Web/Plugins/Payments.Tabby`.
4. In the nopCommerce admin: **Configuration → Payment → Payment methods**, find **Tabby**, and
   click **Install**.
5. Open its configuration page and enter:
   - **Public key** / **Secret key** — from your Tabby merchant dashboard (https://merchant.tabby.ai/).
     Use the `pk_test_...` / `sk_test_...` pair while **Use sandbox** is on.
   - **Merchant code**.
   - **Capture type**.
6. Click **(Re)register webhook** once your store is reachable over HTTPS from the internet — this
   registers `https://yourstore.com/Plugins/Tabby/Webhook` with Tabby and stores a random secret
   that's sent back in the `X-Webhook-Signature` header on every notification, so the plugin can
   verify the request really came from Tabby.

No PostgreSQL-specific code is required: nopCommerce 4.90's data layer (LinqToDB) is already
database-agnostic, and this plugin only uses standard `ISettingService` / `IGenericAttributeService`
storage (no custom entities/migrations), so it works the same on PostgreSQL as on MSSQL.

## Important — verify against Tabby's current API docs before going live

This plugin implements Tabby's public **API v2** checkout/payments endpoints
(`https://api.tabby.ai/api/v2/...`) and the **v1** webhook management endpoint, based on Tabby's
published documentation:
- Create session: `POST /checkout`
- Retrieve payment: `GET /payments/{id}`
- Capture: `POST /payments/{id}/captures`
- Refund: `POST /payments/{id}/refunds`
- Close/void: `POST /payments/{id}/close`
- Register webhook: `POST https://api.tabby.ai/api/v1/webhooks`

Third-party APIs change over time and access/behavior can differ by merchant contract (e.g. whether
your account uses auto-capture, which fields are mandatory for best approval rates, country-specific
requirements). **Before processing real payments**, test thoroughly in sandbox, and confirm the exact
request/response field names and any account-specific requirements against your Tabby integration
dashboard/account manager and the latest docs at https://docs.tabby.ai.

## Files of note

- `TabbyPaymentMethod.cs` — the `IPaymentMethod` implementation (mirrors `PayPalCommercePaymentMethod.cs`).
- `Services/TabbyHttpClient.cs` — thin HTTP wrapper around the Tabby REST API.
- `Services/TabbyService.cs` — maps nopCommerce orders ⇄ Tabby request/response models.
- `Controllers/TabbyController.cs` — admin configuration page.
- `Controllers/TabbyPublicController.cs` — customer return URLs + webhook receiver.
- `Infrastructure/RouteProvider.cs`, `Infrastructure/NopStartup.cs` — routing & DI registration.
