# Ghost Bubble Adventure · Production 10

Dùng bản 10 có quảng cáo và Google Play Billing. Bản 9 miễn phí không còn là phương án bàn giao. Bản 8 chỉ dành cho thử nghiệm nội bộ. Không dùng khóa ký hoặc mã quảng cáo của game cũ.

## Trước khi mở phân phối

1. Xác nhận kênh hỗ trợ, đối tượng tuổi, vùng phân phối, nội dung và quyền tài sản. Đặt bản chính sách song ngữ đã duyệt tại URL HTTPS công khai. Cập nhật mục quảng cáo, Data safety và khai báo ứng dụng trong Play Console theo các phiên bản còn phân phối. Bản dự thảo nằm trong thư mục store của gói bàn giao.
2. Chọn đúng Ghost Bubble Adventure trong AdMob → Privacy & messaging. Thiết lập và xuất bản thông báo đồng ý, từ chối và thay đổi lựa chọn theo các vùng áp dụng sau khi có URL chính sách. [UMP](https://developers.google.com/admob/android/privacy) đã được nối vào game. Không tự đánh dấu đồng ý.
3. Đảm bảo Play Games có thể phục vụ người dùng ngoài danh sách thử trước khi bán. Giữ nguyên bốn SKU, giá trên Play và cấu hình mua một đơn vị. Game lưu ví theo hồ sơ Play Games trên máy. Không hứa phục hồi vật phẩm tiêu hao qua máy mới.
4. Bản 10 xác minh chữ ký trên máy. Chưa triển khai [xác minh tin cậy qua Publisher](https://developer.android.com/google/play/billing/security) và xử lý hoàn tiền tự động liên thiết bị. Cần môi trường tin cậy và quyền Publisher giới hạn để đóng điều kiện này. Không đưa bí mật vào game.
5. Khi được phép phát hành, chỉ tải AAB 10 trong build lên Play, bổ sung symbols tương ứng nếu cần. Chưa gửi bản này lên Play. Chưa chạy kiểm thử theo chỉ thị Owner.

## Khi trang cửa hàng công khai

Liên kết AdMob với đúng com.midflow.ghostbubble. Đặt bản ghi app-ads.txt lấy từ tài khoản tại thư mục gốc website nhà phát triển và hoàn tất [xét duyệt AdMob](https://support.google.com/admob/answer/10564477). Phân phát hiện bị hạn chế. Không tạo lại ba đơn vị quảng cáo.
