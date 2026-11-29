# Corgi Tower: SDK integration demo

A small Unity game (one-tap isometric block stacking) used as the host app for a technical test. It integrates **Firebase**, **Unity IAP**, **Google AdMob** and **AppLovin MAX**, wires them into real game features, and adds an in-app **SDK Lab** screen with one button per SDK feature so each integration can be checked on its own.

<p>
  <img src="docs/home.png" width="240" alt="Home screen">
  <img src="docs/sdk-lab.png" width="240" alt="SDK Lab screen">
  <img src="docs/debugview.png" width="420" alt="Firebase DebugView receiving events">
</p>

## Quick start

1. Install the APK from the GitHub **Releases** page (Android 7.0+, 32 and 64-bit devices, emulators included).
2. Open **Settings → Developer Center › SDK Lab**.
3. Press the buttons in each card and watch the status line, the toast and the log at the bottom.

## What is integrated

| SDK | Version | Used for | Test environment |
|---|---|---|---|
| Firebase Analytics | 14.2.0 | Game, IAP and ad events | DebugView / Realtime |
| Firebase Remote Config | 14.2.0 | `reward_amount`, `block_speed`, `ad_network`, … | Firebase console |
| Firebase Crashlytics | 14.2.0 | Non-fatal exception + test crash | Crashlytics console |
| Unity IAP | 5.6.0 | 2 consumables, 1 non-consumable | Unity test store (see below) |
| Google Mobile Ads (AdMob) | plugin 11.6.0 / SDK 25.5.0 | Banner, interstitial, rewarded, UMP consent | Google test ad units |
| AppLovin MAX | plugin 8.6.6 / SDK 13.6.4 | Banner, interstitial, rewarded | Editor stub ads (needs a key on device) |

Built with **Unity 6000.0.83f1**, URP, IL2CPP, ARMv7 + ARM64 + x86_64, package `com.sdkdemo.integration`.

## SDK Lab: one button per feature

| Card | Buttons | Expected result |
|---|---|---|
| Firebase | Log Event, Fetch Remote Config, Log Exception, Test Crash | Event in DebugView, config values refresh, non-fatal and crash in Crashlytics |
| Unity IAP | Buy 500, Buy No Ads, Restore | Purchase dialog → coins / "No forced ads" granted |
| AdMob | Interstitial, Rewarded, Banner, Open Ad Inspector | Google test ads; Ad Inspector shows each ad unit's requests |
| AppLovin MAX | Interstitial, Rewarded, Banner, Open Mediation Debugger | Works once the SDK key is added (see below) |

The ad buttons call one network directly, independent of Remote Config and the game flow.

## Where the SDKs are used in the game

| Feature | SDK |
|---|---|
| Revive after a miss, double coins on the result screen, free coins in the shop | Rewarded ad |
| Every 3rd run end | Interstitial (skipped after buying "No forced ads") |
| Home screen | Banner (hidden after buying "No forced ads") |
| Shop coin packs and "No forced ads" | Unity IAP |
| Block speed, free-coin amount, which ad network serves the game | Remote Config |

## Checking Firebase

Events are sent to the Firebase project in `Assets/google-services.json`. To view them, ask the owner to add you as **Viewer** (Firebase console → Project settings → Users and permissions).

| Where | Setup on the device | Delay |
|---|---|---|
| **Analytics → Realtime** (Google Analytics) | none | a few minutes |
| **DebugView** | `adb shell setprop debug.firebase.analytics.app com.sdkdemo.integration`, then reopen the app (resets on reboot) | seconds |
| Analytics → Events | none | 24–48 h |

Event names state what happened, so the stream reads at a glance:

| Area | Examples |
|---|---|
| Game | `game_start`, `game_over` (`score`), `revive_completed`, `skin_unlocked` |
| IAP | `iap_click_coins_500`, `iap_success_coins_500` (`value`, `currency`, `transaction_id`), `iap_cancel_…`, `iap_failed_…` |
| Ads | `{network}_{format}_{step}_{placement}`, e.g. `admob_rewarded_open_revive`, `max_interstitial_close_run_end` |

Ad steps: `request`, `not_ready`, `open`, `click`, `reward`, `close`, `failed`. Every ad event also carries `ad_network`, `ad_format` and `placement` parameters.

> On emulators the clock can drift ahead of real time. DebugView then shows nothing even though uploads succeed. Re-sync the emulator clock if that happens.

## Remote Config keys

| Key | Default | Effect |
|---|---|---|
| `reward_amount` | 100 | Coins from the shop's free rewarded ad |
| `block_speed` | 3.5 | Base speed of the moving block |
| `ad_network` | `admob` | `admob` or `max`: which network serves the game's ads. The other one is used when the chosen one has no ad ready |
| `welcome_message`, `ads_enabled`, `iap_enabled` | — | Shown in the Firebase card |

## Unity IAP and the test store

The app first connects to **Google Play Billing**. The app is not published on Play Console, so Play reports `BillingUnavailable` and the service falls back to **Unity's test store**: a purchase dialog with no real charge. The status line in the IAP card shows which store is active. Purchases follow the IAP 5 flow: grant and save, then confirm, with transaction ids stored so a re-delivered order is never granted twice.

To use real Google Play billing: upload the app to Play Console and create the products `coins_500`, `coins_2500` (consumable) and `remove_ads` (non-consumable).

## AdMob notes

- Google's public **test** App ID and ad unit IDs are used (`Assets/_Project/Scripts/Ads/AdMobAds.cs`, Google Mobile Ads settings). Swap them for real ones before release.
- UMP consent runs before the SDK starts. The form only appears in regulated regions.
- **Ad Inspector** opens only on registered test devices. Add your device's hashed id (AdMob prints it in logcat as `setTestDeviceIds(...)`) to `TestDeviceIds` in `AdMobAds.cs`.
- The **Adapters** tab of Ad Inspector lists AdColony / AppLovin / Liftoff as *Failed*. Those are mediation groups configured on Google's demo account behind the test App ID. This project intentionally ships no mediation adapters (MAX is integrated as its own SDK), so these entries are expected.

## AppLovin MAX: adding the SDK key

AppLovin is currently not accepting new publisher accounts, so no SDK key was available while building this. The integration is complete and has been verified with MAX's **Editor stub ads**:

<img src="docs/max-editor-stub.png" width="240" alt="MAX stub rewarded ad in the Editor">

In the Editor, pressing Play makes the MAX card read *Ready · Editor stub ads*, and all its buttons work. On a device without a key the card reads *Not configured*, and the game keeps using AdMob.

To test MAX on a device:

1. **AppLovin → Integration Manager** → paste the **SDK Key**.
2. Fill `BannerUnit`, `InterstitialUnit`, `RewardedUnit` at the top of `Assets/_Project/Scripts/Ads/MaxAds.cs` with Android ad unit ids.
3. Build. Use the MAX buttons in SDK Lab. Optionally set Remote Config `ad_network = max` so the game's own placements use MAX.
4. For test ads, register the device in the AppLovin dashboard (MAX → Test Mode) and use **Open Mediation Debugger** to check each ad unit.

## Project layout

```
Assets/_Project/Scripts
├── Core/       SDKBootstrapper (creates services, binds screens), GameFlow (run lifecycle)
├── Firebase/   FirebaseInitializer, AnalyticsService, RemoteConfigService, CrashlyticsService
├── IAP/        IAPService (Unity IAP 5, test store fallback)
├── Ads/        AdService (picks the network) · AdNetwork base · AdMobAds · MaxAds
├── Gameplay/   StackGame, Corgi, GameFeedback
├── Economy/    PlayerData (PlayerPrefs JSON), SkinCatalog
└── UI/         Screens, ScreenRouter, SdkTestPanel, FirebasePanel, LogView, Toast
```

SDK services are plain C# classes created by `SDKBootstrapper`. Screens are MonoBehaviours that receive them through `Bind(...)`. The game starts on local data straight away, and each SDK switches on when it is ready, so a missing network or SDK never blocks play.

Ad callbacks are handled on the SDK's thread so analytics fire while a fullscreen ad covers the paused game. Anything that touches game state is posted back to the Unity main thread.

## Building

- Open with Unity **6000.0.83f1**. Platform: Android.
- Keep the package name `com.sdkdemo.integration`: `google-services.json` is tied to it.
- Android dependencies are resolved by External Dependency Manager into `Assets/Plugins/Android/mainTemplate.gradle`. If they look stale: **Assets → External Dependency Manager → Android Resolver → Force Resolve**.
- Scene: `Assets/_Project/Scenes/SDKDemo.unity`.
