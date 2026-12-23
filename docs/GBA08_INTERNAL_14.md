# Ghost Bubble Adventure · Internal 14

## Đơn thử 100 xu trên Samsung

Ngày 23/12/2026, giờ UTC. Đơn thử hiển thị trong Google Play Console và ví QA trên cùng lượt kiểm thử. Không lưu email, mã đơn hoặc token vào báo cáo.

| Giờ | Nguồn | Sự kiện |
|---|---|---|
| 11:02:27 | Play | Nhận đơn |
| 11:02:28 | Play | Xử lý đơn |
| 11:07:28 | Play | Hoàn tiền |
| 11:27:35 | Samsung | Ví QA bản 13 lưu 100 xu, 0 vé, revision 1, trạng thái Granted ở cả bản chính và bản dự phòng |

Bản lưu muộn hơn lúc hoàn tiền 20 phút 07 giây. UI thanh toán từng giữ game ở nền. Bản 13 gọi Pending trực tiếp từ OnPurchasePending, có thể cấp từ thông báo cũ mà chưa tra lại quyền sở hữu. Log không có lý do hoàn tiền chi tiết hay mã lỗi consume. Không suy diễn đã tiêu thụ thành công.

## Thay đổi bản 14

- PlayCatalog dùng thông báo giao dịch làm tín hiệu tra lại. Chỉ xử lý PendingOrder trong danh sách vừa nhận, kiểm tra tài khoản, token, SKU và số lượng trước khi ghi, sau đó mới ConfirmPurchase. Đơn đã xác nhận không cấp lại.
- Mở ví khi chưa kết nối sẽ tra đơn kể cả khi có khoản đang giữ. Lỗi xác nhận được thử lại bằng một lượt tra sau 3 giây nếu vẫn đúng phiên. Phản hồi thành công muộn phải qua xác minh và khớp sổ. Không có đơn, mất mạng và chờ xác nhận là ba tình huống riêng.
- Không hồi tố bằng cách sửa file lưu. Ví 13 đã cấp trước đây vẫn giữ khóa nếu thiếu bằng chứng xác thực cho token đó. Không dùng tên gói, số xu, thời gian hoặc danh sách trống để tự xóa, hoàn hoặc xác nhận. Cần nguồn xác minh Publisher gắn đúng token để xử lý quyền lợi cũ. Dữ liệu QA tách riêng khỏi ví thường.
- UMP trong Settings phân biệt cần xin đồng ý lần đầu, có tùy chọn riêng tư, không cần và lỗi. Chỉ gọi biểu mẫu sau cập nhật thành công. Không ép khu vực, đặt lại lựa chọn hay khởi tạo quảng cáo từ Settings.
- Trước khi yêu cầu video, đợi Unity giải phóng tài nguyên không còn tham chiếu, sau đó kiểm tra lại yêu cầu, cửa sổ và hồ sơ. Có thể tăng thời gian chờ tải. Không thay đổi độ phân giải hay chất lượng ảnh. So sánh với mốc cuối video 479,1 MiB của 13, ngưỡng PSS khi quảng cáo 350 MiB.

## Kiểm tra cục bộ

57 bài PlayIntegration và 9 bài GBA08 đạt. IntegrationChecks.Run trên Unity 6000.3.28f1 Android đạt với dữ liệu mô phỏng, gồm danh sách Play trống không cấp xu, xác minh sai, callback, cấp trùng, ví khi khởi động lại và khóa sau hoàn tiền. Các kiểm tra cấu trúc luồng UMP và video không chứng minh kết quả trên thiết bị. Xem hướng dẫn build trong Tools/GBA08/README.md. Chỉ dành cho Internal, không dùng AAB này cho Production.
