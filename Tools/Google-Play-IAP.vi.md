> Archived legacy proposal. Superseded by docs/RELEASE_STRATEGY.md and docs/ECONOMY_DESIGN.md. Do not execute production steps.
# Triển khai mua hàng Google Play cho Best Halloween Bubble Shooter

Rà soát ngày 05/12/2026. Tên hiển thị là **Best Halloween Bubble Shooter**. Mã ứng dụng Android là `com.midflow.ghostbubblehalloween`. Giữ mã này cho bản cập nhật và dùng đúng mã khi đăng ký ứng dụng, sản phẩm và Firebase.

## Hiện trạng dự án

- **Quảng cáo:** chưa thấy SDK quảng cáo hoặc luồng gọi quảng cáo đang hoạt động. Mã AdMob trong gameplay là dòng chú thích. Manifest của APK QA cũ được rà có quyền Internet và Billing, không có quyền Advertising ID. Khi nộp AAB, kiểm tra lại SDK và manifest của đúng bản phát hành trước khi khai báo Ads và Data safety. [Data safety của Google Play](https://support.google.com/googleplay/android-developer/answer/10787469)
- **Mua hàng:** dự án vẫn chứa Soomla, các JAR dùng `IInAppBillingService` cũ và khai báo activity thanh toán của Soomla trong manifest. Unity IAP hiện chưa có trong manifest package. Luồng cũ lấy số đá từ chữ trên nút và giữ trong biến tạm, nên callback đến muộn có thể cấp sai. Bản QA đã tắt mua hàng thật. [Manifest Android](../Assets/Plugins/Android/AndroidManifest.xml) · [Mã luồng mua hiện tại](../Assets/SweetHalloween/Scripts/GUI/AnimationManager.cs)

## 1. Tạo ứng dụng và sản phẩm

1. Trong Play Console, chọn ứng dụng đang dùng mã `com.midflow.ghostbubblehalloween`. Nếu chưa có ứng dụng, tạo mục ứng dụng với tên mới. Hoàn tất hồ sơ nhà phát triển và hồ sơ thanh toán dành cho ứng dụng có giao dịch.
2. Trong **Monetize with Play → Products → In-app products**, tạo bốn sản phẩm mua một lần. Mỗi giao dịch cấp đá rồi tiêu thụ giao dịch để người chơi có thể mua lại. Giữ mã SKU nếu sản phẩm tương ứng đã tồn tại. Đặt tên, mô tả, tùy chọn mua, giá và khu vực sử dụng, rồi kích hoạt sản phẩm. Đối chiếu số đá trong game và backend với bảng dưới đây. [Hướng dẫn tạo sản phẩm](https://support.google.com/googleplay/android-developer/answer/1153481)

| SKU | Số đá mỗi đơn vị mua | Loại trong Unity IAP |
|---|---:|---|
| `pack1` | 10 | Consumable |
| `pack2` | 50 | Consumable |
| `pack3` | 100 | Consumable |
| `pack4` | 150 | Consumable |

## 2. Thay Soomla bằng Unity IAP 5

1. Cài `com.unity.purchasing` nhánh 5.x tương thích với Editor đang dùng. Xuất dự án Gradle và chạy `gradlew.bat :launcher:dependencyInsight --dependency com.android.billingclient:billing --configuration releaseRuntimeClasspath` để xác nhận phiên bản Billing thực sự được giải quyết. Kiểm tra manifest đã merge có `com.google.android.play.billingclient.version`. Tại thời điểm rà soát, thời hạn gia hạn cho Billing 7 đã qua. Dùng Billing 8 hoặc 9 theo phiên bản Unity IAP tương thích và đối chiếu lại chính sách trước khi upload. [Unity IAP](https://docs.unity.com/en-us/iap/set-up-in-app-purchasing) · [Lịch hỗ trợ Google Play Billing](https://developer.android.com/google/play/billing/deprecation-faq)
2. Đăng ký bốn SKU dạng `Consumable`, kết nối store, tải sản phẩm và đồng bộ các đơn chờ xử lý khi app khởi động. Giá trên các nút mua lấy từ dữ liệu bản địa hóa do Play trả về. Khóa nút trong lúc xin mua và hiển thị trạng thái đang xử lý khi chưa xác nhận. [Danh mục Unity IAP](https://docs.unity.com/en-us/iap/code-catalog) · [Luồng đơn hàng](https://docs.unity.com/en-us/iap/purchases)
3. Khi Unity IAP đã thay thế luồng cũ, xóa mã khởi tạo, callback, prefab sự kiện và JAR Soomla khỏi bản phát hành. Cập nhật manifest để bỏ application class `com.soomla.SoomlaApp`, activity và metadata thanh toán Soomla. Rà manifest và cây Gradle đã merge để xác nhận chỉ còn một đường xử lý thanh toán.

## 3. Xác minh giao dịch và lưu ví

1. Tạo dự án Firebase/Google Cloud cho app, bật Firebase Auth, Firestore và Google Play Developer API. Cấu hình Cloud Run với service account riêng, cấp quyền đọc giao dịch cần thiết cho app trong Play Console và quyền ghi các dữ liệu ví cần thiết trong Firestore. Backend xác minh Firebase ID token để lấy UID. Giữ quyền Google Play ở phía máy chủ. [Quyền truy cập Google Play Developer API](https://developers.google.com/android-publisher/getting_started) · [Xác minh Firebase ID token](https://firebase.google.com/docs/auth/admin/verify-id-tokens)
2. Từ `OnPurchasePending`, gửi biên nhận hoặc purchase token cho Cloud Run. Backend gọi `purchases.productsv2.getproductpurchasev2` với mã ứng dụng cố định. Chỉ cấp khi Google báo đã thanh toán, SKU khớp danh mục và giao dịch gắn với đúng tài khoản. Dùng ID tài khoản được làm mờ khi mở luồng mua để đối chiếu phía server. Lấy số lượng mua từ dữ liệu đã xác minh nếu bật mua nhiều đơn vị. [API xác minh sản phẩm](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.productsv2/getproductpurchasev2) · [An toàn giao dịch](https://developer.android.com/google/play/billing/security)
3. Ghi tăng ví và nhật ký giao dịch trong cùng giao dịch Firestore, với một khóa duy nhất theo purchase token. Nếu token đã được xử lý, trả lại kết quả cũ cho cùng UID. Game chỉ gọi `ConfirmPurchase` khi backend đã ghi bền vững. Để Unity IAP xử lý xác nhận và tiêu thụ giao dịch trong kiến trúc này. Nếu mất mạng sau thanh toán, giữ trạng thái chờ và thử lại khi mở ứng dụng. Google Play có thể hoàn tiền nếu giao dịch chưa được xác nhận trong ba ngày kể từ khi chuyển sang trạng thái đã thanh toán. [Xác nhận đơn Unity IAP](https://docs.unity.com/en-us/iap/purchases) · [Xử lý giao dịch Google Play](https://developer.android.com/google/play/billing/integrate)
4. Khi chuyển ví cũ, dùng mốc di trú ghi một lần theo tài khoản và xác định cách xử lý số dư cũ có thể bị sửa trên thiết bị. Giữ lối chơi offline cho chiến dịch. Với ví đã liên kết, đồng bộ số dư từ server và dùng mã giao dịch duy nhất cho mỗi lần chi đá để gửi lại yêu cầu an toàn.

## 4. Kiểm thử trên Google Play

1. Tạo AAB release, tăng `versionCode` vượt bản đã nộp trước, ký bằng upload key đã đăng ký và tải lên **Internal testing**. Bật Play App Signing theo cấu hình của app. Dùng thiết bị thử riêng hoặc sao lưu tiến độ trước khi đổi từ APK debug sang bản Play có chứng chỉ khác. [Ký ứng dụng Android](https://developer.android.com/studio/publish/app-signing) · [Internal testing](https://support.google.com/googleplay/android-developer/answer/9845334)
2. Thêm tài khoản vào danh sách người kiểm thử của track và **License testing**. Chấp nhận lời mời bằng đúng tài khoản Google rồi cài từ Play Store. Kiểm tra giá bản địa hóa, mua từng SKU, mua lại một gói, hủy, thẻ thử bị từ chối và giao dịch chờ được duyệt hoặc hủy. [Kiểm thử Google Play Billing](https://developer.android.com/google/play/billing/test)
3. Kiểm tra mất mạng sau khi thanh toán, app bị đóng trước khi nhận đá, callback lặp với cùng token, xác nhận thất bại, đăng nhập trên thiết bị thứ hai, di trú ví cũ và giao dịch hoàn tiền. Mỗi giao dịch thành công chỉ cấp đúng số đá một lần. Lưu bằng chứng từ bản Play Internal testing trước khi mở bán.
