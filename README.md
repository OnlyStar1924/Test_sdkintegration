# SDK Integration Demo -- Unity

## 1. Giới thiệu

Project demo tích hợp các SDK trên Unity, tập trung vào cấu hình, khởi
tạo, xử lý callback và kiểm thử hoạt động. Không yêu cầu phát triển game
hoàn chỉnh.

Các phần đã thực hiện: - Firebase Analytics - Unity IAP 5.6.0 - Google
AdMob - Shared Ads Manager -- chuẩn bị kiến trúc để mở rộng AppLovin MAX

## 2. Môi trường

  Thành phần          Thông tin
  ------------------- ---------------------------
  Unity               6000.0.4f1
  Nền tảng            Android
  Thiết bị kiểm thử   Samsung Galaxy S23
  Unity IAP           5.6.0
  Package name        `com.test.sdkintegration`

## 3. Firebase Analytics

-   Tích hợp Firebase SDK và cấu hình `google-services.json`.
-   Khởi tạo Firebase, kiểm tra dependency và gửi custom event.
-   Android: đã kiểm tra event trên Firebase DebugView, gồm
    `sdk_test_event`.
-   Unity Editor: sử dụng Mock để ghi log, không gửi Analytics event
    thật.

## 4. Unity IAP

### Sản phẩm

  Product ID          Loại             Quyền lợi
  ------------------- ---------------- ----------------
  `test_coins_100`    Consumable       Cộng 100 Coins
  `test_remove_ads`   Non-Consumable   Tắt quảng cáo

### Chức năng

-   Tích hợp Unity IAP 5.6.0: khởi tạo Store, lấy thông tin sản phẩm và
    xử lý luồng mua hàng.
-   Mock Payment hỗ trợ Success, Failed, Pending, Complete Pending và
    Cancel.
-   Logic cấp Coin và Remove Ads được dùng chung giữa các luồng.

**Giới hạn kiểm thử:** Chưa có tài khoản Google Play Console nên chưa
thể tạo ứng dụng và sản phẩm IAP với giá bán thật, thiết lập License
Tester hoặc chạy Google Play Sandbox Purchase. Mock Payment chỉ mô phỏng
luồng nội bộ, không phải giao dịch Google Play thật.

-   Restore đã được loại bỏ theo yêu cầu.
-   Refund Remove Ads hiện chỉ là mô phỏng nội bộ, không thực hiện hoàn
    tiền trên Google Play.

## 5. Google AdMob

-   Tích hợp và khởi tạo Google Mobile Ads SDK.
-   Hỗ trợ Banner, Interstitial và Rewarded.
-   Sử dụng Test Ad Unit IDs trong quá trình phát triển.
-   Rewarded callback kết nối với logic cộng Coins; chỉ cấp thưởng khi
    nhận callback xác nhận phần thưởng.
-   Remove Ads được kết nối với hệ thống quảng cáo để tắt quảng cáo khi
    người dùng sở hữu quyền này.

## 6. Shared Ads Manager và AppLovin MAX

Project chuẩn bị kiến trúc quản lý quảng cáo tập trung:

``` text
AdsTestUI
    |
SharedAdsManager
    |
    +-- AdMobManager
    |
    +-- AppLovin MAX Adapter (điểm mở rộng)
```

-   `AdsTestUI`: điều khiển UI và hiển thị trạng thái.
-   `SharedAdsManager`: điều phối yêu cầu quảng cáo.
-   `AdMobManager`: giao tiếp với Google Mobile Ads SDK.
-   MAX có thể được bổ sung thông qua Adapter mà không cần viết lại UI.

**Giới hạn AppLovin MAX:** Chưa tích hợp và kiểm thử MAX thực tế vì
AppLovin thông báo hiện chưa tiếp nhận tài khoản Publisher mới. Do đó
project chưa có SDK Key và Ad Unit ID hợp lệ để khởi tạo MAX hoặc hiển
thị quảng cáo. Shared Ads Manager mới là phần kiến trúc đã chuẩn bị,
không phải bằng chứng MAX đã hoạt động.

## 7. Hướng dẫn kiểm thử nhanh

**Firebase** 1. Kiểm tra `google-services.json` và package name. 2.
Build Android, gửi custom event và kiểm tra Firebase DebugView.

**IAP** 1. Mở IAP Test UI. 2. Thử Success, Failed, Pending, Complete
Pending và Cancel. 3. Kiểm tra Coin và trạng thái Remove Ads. 4. Google
Play Sandbox cần Google Play Console, sản phẩm IAP, giá bán và License
Tester.

**AdMob** 1. Kiểm tra App ID và Test Ad Unit IDs. 2. Build Android, thử
Banner, Interstitial và Rewarded. 3. Xác nhận callback Rewarded cập nhật
Coin.

**AppLovin MAX** - Chưa thể kiểm thử cho đến khi có tài khoản Publisher
được duyệt, SDK Key và Ad Unit ID hợp lệ.
