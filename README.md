# Corgi Tower - SDK Demo

Bài test tích hợp SDK. Mình làm một game xếp khối nhỏ (Corgi Tower) để gắn các SDK vào chỗ dùng thật, thay vì chỉ để mấy nút bấm rời rạc.

SDK đã tích hợp: Firebase (Analytics, Remote Config, Crashlytics), Unity IAP, Google AdMob, AppLovin MAX.

<img src="docs/home.png" width="230"> <img src="docs/sdk-lab.png" width="230">

## Cài và test

APK nằm ở mục Releases. Chạy được từ Android 7.0, máy 32-bit hay 64-bit đều được, giả lập Nox/LDPlayer cũng chạy.

Muốn test riêng từng SDK thì vào Settings > Developer Center > SDK Lab. Mỗi SDK có một thẻ với vài nút bấm, bên dưới có log để xem SDK trả về gì.

Ngoài ra trong game cũng dùng thật:
- Thua thì có thể xem rewarded để hồi sinh, hoặc nhân đôi xu ở màn kết quả. Ở Shop có nút xem video lấy xu.
- Cứ 3 ván thì hiện 1 interstitial.
- Banner ở màn Home.
- Shop có 2 gói xu và gói "No forced ads". Mua gói này thì tắt interstitial và banner, rewarded vẫn giữ vì người chơi tự bấm xem.

## Phiên bản

- Unity 6000.0.83f1
- Firebase Unity SDK 14.2.0
- Unity IAP 5.6.0
- Google Mobile Ads 11.6.0
- AppLovin MAX plugin 8.6.6

## Firebase

Event mình bắn khá nhiều, tên đặt sao cho đọc là biết chuyện gì xảy ra, ví dụ `game_over`, `iap_success_coins_500`, `admob_rewarded_open_revive` (rewarded AdMob đang mở ở chỗ hồi sinh).

Để xem được thì cần được mời vào project Firebase (quyền Viewer là đủ). Cách dễ nhất là vào Analytics > Realtime, không phải làm gì trên máy, đợi vài phút là có. Nếu muốn xem ngay từng event thì dùng DebugView, nhưng phải chạy lệnh này trên máy test trước rồi mở lại app:

```
adb shell setprop debug.firebase.analytics.app com.sdkdemo.integration
```

Mình test trên Nox, event lên DebugView và dashboard bình thường:

<img src="docs/debugview.png" width="520">

<img src="docs/firebase-dashboard.png" width="720">

Remote Config có mấy key: `reward_amount` (số xu khi xem video ở Shop), `block_speed` (tốc độ khối), `ad_network` (`admob` hoặc `max`, chọn mạng quảng cáo cho game).

## Unity IAP

App chưa lên Google Play nên Google Play Billing không dùng được, app sẽ tự chuyển sang test store của Unity. Bấm mua sẽ hiện hộp thoại Buy/Cancel, không mất tiền thật. Nếu muốn mua thật thì phải đưa app lên Play Console và tạo 3 sản phẩm `coins_500`, `coins_2500`, `remove_ads`.

## AdMob

Dùng App ID và ad unit test của Google nên cài vào máy nào cũng ra quảng cáo test.

Nút Open Ad Inspector chỉ mở được trên máy đã khai báo là test device. Mã máy in trong logcat, thêm vào `TestDeviceIds` ở `AdMobAds.cs` là được. Trong Ad Inspector, tab Adapters có mấy dòng đỏ (AdColony, AppLovin, Liftoff): đó là mediation của tài khoản demo Google, app này không dùng mediation nên báo vậy là đúng.

## AppLovin MAX

Phần này chưa test được trên máy thật. AppLovin đang tạm ngưng nhận tài khoản publisher mới nên mình không lấy được SDK Key. Code thì đã xong, và đã chạy thử bằng quảng cáo giả lập của MAX trong Unity Editor:

<img src="docs/max-editor-stub.png" width="200">

Trên máy chưa có key thì thẻ MAX trong SDK Lab sẽ ghi "Not configured", game tự dùng AdMob nên không bị ảnh hưởng.

Nếu anh/chị có key thì làm như sau:
1. Trong Unity vào AppLovin > Integration Manager, dán SDK Key. MAX Ad Review đang tắt vì nó cần key, có key rồi thì bật lại ở đây nếu muốn.
2. Điền 3 ad unit ID (Android) vào đầu file `Assets/_Project/Scripts/Ads/MaxAds.cs`.
3. Build lại, vào SDK Lab bấm các nút ở thẻ AppLovin MAX. Muốn game dùng MAX luôn thì đổi `ad_network` thành `max` trên Remote Config.

## Build

Mở project bằng Unity 6000.0.83f1, chuyển sang Android, scene là `Assets/_Project/Scenes/SDKDemo.unity`. Đừng đổi package name `com.sdkdemo.integration`, vì Firebase gắn với nó. Nếu build báo thiếu thư viện Android thì chạy Assets > External Dependency Manager > Android Resolver > Force Resolve.

Code của mình nằm hết trong `Assets/_Project/Scripts`.
