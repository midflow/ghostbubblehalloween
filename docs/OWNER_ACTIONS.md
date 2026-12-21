# Ghost Bubble Adventure · Production 11

Thay AAB 10 trong bản nháp bằng AAB 11 có quảng cáo và Google Play Billing. Bản 9 miễn phí không còn là phương án bàn giao. Bản 8 chỉ dành cho thử nghiệm nội bộ. Không dùng khóa ký hoặc mã quảng cáo của game cũ.

## Đã lưu trên Console

- Play Production 10 (2.0.0) là bản nháp, có ReTrace và native symbols. Dùng đúng tệp mapping và native symbols của bản 11 khi thay AAB. Đã lưu khai báo có quảng cáo. Chưa gửi xét duyệt.
- AdMob đã lưu nháp European regulations (EN, có nút từ chối) và US states (en-US, opt-out) cho riêng Ghost Bubble Adventure. Cả hai công tắc Publish đều tắt. Không tạo trùng.

## Trước khi mở phân phối

1. Xác nhận kênh hỗ trợ, đối tượng tuổi, vùng phân phối, nội dung và quyền tài sản. Đặt bản chính sách song ngữ đã duyệt tại URL HTTPS công khai. Hoàn tất Data safety và khai báo ứng dụng trong Play Console theo các phiên bản còn phân phối. Bản dự thảo nằm trong thư mục store của gói bàn giao.
2. Chọn đúng Ghost Bubble Adventure trong AdMob → Privacy & messaging. Bổ sung URL chính sách cho ứng dụng và duyệt hai bản nháp thông báo đồng ý, từ chối và thay đổi lựa chọn theo các vùng áp dụng sau khi có URL chính sách. [UMP](https://developers.google.com/admob/android/privacy) đã được nối vào game. Không tự đánh dấu đồng ý.
3. Đảm bảo Play Games có thể phục vụ người dùng ngoài danh sách thử trước khi bán. Giữ nguyên bốn SKU, giá trên Play và cấu hình mua một đơn vị. Game lưu ví theo hồ sơ Play Games trên máy. Không hứa phục hồi vật phẩm tiêu hao qua máy mới.
4. Bản 11 xác minh chữ ký trên máy. Chưa triển khai [xác minh tin cậy qua Publisher](https://developer.android.com/google/play/billing/security) và xử lý hoàn tiền tự động liên thiết bị. Cần môi trường tin cậy và quyền Publisher giới hạn để đóng điều kiện này. Không đưa bí mật vào game.
5. Chỉ Owner gửi xét duyệt và phát hành từ bản nháp đã lưu. Chưa chạy kiểm thử theo chỉ thị Owner.

## Khi trang cửa hàng công khai

Liên kết AdMob với đúng com.midflow.ghostbubble. Đặt bản ghi app-ads.txt lấy từ tài khoản tại thư mục gốc website nhà phát triển và hoàn tất [xét duyệt AdMob](https://support.google.com/admob/answer/10564477). Phân phát hiện bị hạn chế. Không tạo lại ba đơn vị quảng cáo.

## Khai báo chưa lưu

- Play yêu cầu xác nhận quyền truy cập đầy đủ, cả phần trả phí. Cần bảo đảm người đánh giá có thể truy cập Play Games và cửa hàng trước khi xác nhận. Hướng dẫn dự thảo bằng tiếng Anh bên dưới.
- Cần xác nhận độ tuổi mục tiêu, email IARC, thông tin về ứng dụng chính phủ, tài chính, sức khỏe, tư cách người bán và điều khoản. Không tự chấp nhận cam kết.
- Bản 11 khai báo AD_ID cho AdMob. Giữ khai báo sử dụng mã nhận dạng quảng cáo. Nếu Play Console vẫn cảnh báo, kiểm tra mã phiên bản của các bản còn hoạt động trên từng kênh.

> Play the campaign offline with Play. No game-specific account is needed. For optional purchases, use an Android device signed in to Google Play with a Play Games profile. Open Shop > Google Play. Sign in if prompted. The four optional consumables are coins and tickets for assists. No paid subscription is required. Do not make a real purchase.
