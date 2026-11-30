# Corgi Tower: SDK Demo

Game Unity nhỏ (xếp khối, một chạm) dùng để làm bài test tích hợp SDK: **Firebase, Unity IAP, Google AdMob, AppLovin MAX**.

<p>
  <img src="docs/home.png" width="230" alt="Màn hình chính">
  <img src="docs/sdk-lab.png" width="230" alt="Màn SDK Lab">
</p>

## Cách test nhanh

1. Tải file APK ở mục **Releases** của repo và cài lên máy Android 7.0 trở lên. Máy 32-bit, 64-bit và giả lập đều chạy được.
2. Vào **Settings → Developer Center › SDK Lab**.
3. Mỗi SDK có một thẻ riêng với các nút test. Bấm từng nút rồi xem dòng trạng thái, thông báo nhỏ và log ở cuối màn.

## Mỗi SDK làm gì trong app

| SDK | Phiên bản | Dùng để | Môi trường test |
|---|---|---|---|
| Firebase Analytics | 14.2.0 | Ghi event chơi game, mua hàng, quảng cáo | DebugView / Realtime |
| Firebase Remote Config | 14.2.0 | Chỉnh tốc độ khối, số xu thưởng, chọn mạng quảng cáo | Firebase Console |
| Firebase Crashlytics | 14.2.0 | Báo lỗi và crash | Firebase Console |
| Unity IAP | 5.6.0 | Mua 500 xu, 2.500 xu, gói bỏ quảng cáo | Test store, không mất tiền |
| AdMob | 11.6.0 | Banner, interstitial, rewarded | Quảng cáo test của Google |
| AppLovin MAX | 8.6.6 | Banner, interstitial, rewarded | Cần SDK Key (xem bên dưới) |

Trong game:
- **Rewarded:** hồi sinh, nhân đôi xu, nhận xu miễn phí ở Shop.
- **Interstitial:** sau mỗi 3 ván.
- **Banner:** ở màn Home.
- Mua gói **No forced ads** sẽ tắt interstitial và banner. Rewarded vẫn giữ vì người chơi tự chọn xem.

## Xem event trên Firebase

Cần được mời vào project Firebase với quyền **Viewer** (Project settings → Users and permissions).

| Cách xem | Cần làm gì trên máy | Độ trễ |
|---|---|---|
| **Realtime** (Analytics → View more in Google Analytics → Realtime) | Không cần gì | Vài phút |
| **DebugView** | Chạy lệnh `adb shell setprop debug.firebase.analytics.app com.sdkdemo.integration` rồi mở lại app | Vài giây |

Tên event đọc là hiểu, ví dụ:
- `game_start`, `game_over`
- `iap_success_coins_500`, `iap_cancel_remove_ads`
- `admob_rewarded_open_revive`, tức là quảng cáo rewarded của AdMob đang hiện ở nút hồi sinh

<img src="docs/debugview.png" width="560" alt="Event hiện trên DebugView">

## Ghi chú

- **Unity IAP:** app chưa đưa lên Google Play nên Google Play báo không dùng được. App tự chuyển sang **test store** của Unity, hiện hộp thoại mua và không trừ tiền thật.
- **AdMob:** đang dùng App ID và Ad Unit ID test của Google. Nút **Open Ad Inspector** chỉ mở được trên máy đã đăng ký làm test device (thêm mã máy vào `TestDeviceIds` trong `AdMobAds.cs`). Trong Ad Inspector, tab Adapters có vài dòng đỏ (AdColony, AppLovin, Liftoff). Điều đó là bình thường, vì app không dùng mediation.
- **Remote Config `ad_network`:** đặt `admob` hoặc `max` để chọn mạng quảng cáo cho game mà không cần build lại.

## AppLovin MAX: thêm SDK Key

AppLovin hiện **không nhận đăng ký tài khoản publisher mới**, nên lúc làm bài mình chưa có SDK Key. Phần tích hợp đã viết xong và đã test bằng **quảng cáo giả lập của MAX trong Unity Editor** (bấm Play là chạy được).

<img src="docs/max-editor-stub.png" width="200" alt="Quảng cáo MAX giả lập trong Editor">

Trên điện thoại chưa có key, thẻ MAX sẽ ghi *Not configured* và game vẫn dùng AdMob bình thường. Để test MAX trên máy:

1. Unity → **AppLovin → Integration Manager** → dán SDK Key.
2. Điền 3 Ad Unit ID (Android) vào đầu file `Assets/_Project/Scripts/Ads/MaxAds.cs`.
3. Build lại, rồi bấm các nút trong thẻ AppLovin MAX ở SDK Lab.

## Build từ source

- Unity **6000.0.83f1**, platform Android. Scene chính: `Assets/_Project/Scenes/SDKDemo.unity`.
- Giữ nguyên package `com.sdkdemo.integration`, vì Firebase gắn với package này.
- Nếu thiếu thư viện Android: **Assets → External Dependency Manager → Android Resolver → Force Resolve**.

Code chính nằm trong `Assets/_Project/Scripts`: `Ads/` (AdMob, MAX), `IAP/`, `Firebase/`, `Gameplay/`, `UI/`.
