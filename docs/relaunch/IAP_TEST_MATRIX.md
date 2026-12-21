# Nghiệm thu bốn SKU

Chạy từng dòng trên bản Internal được phép thử, mỗi SKU với một tài khoản thử có ví đã ràng buộc. Lưu phiên bản, SKU, trạng thái, chênh lệch xu và vé, kết quả sau khởi động lại. Không lưu token, hóa đơn hay dữ liệu nhận diện. **Tất cả kiểm thử giao dịch Play trên package mới đều NOT_RUN.** IntegrationChecks và StoreLedger chỉ kiểm tra hợp đồng cục bộ.

|Thao tác|Kết quả bắt buộc|
|---|---|
|Mất mạng, SKU chưa kích hoạt, thiếu giá hoặc sai vùng|Thông báo không khả dụng, không mở mua. Có thể chơi và Retry|
|Nạp giá, đổi vùng thử hợp lệ|Tên và giá khớp Play. Kiểm tra lại ProductDetails trước khi mua|
|Hủy, Test card always declines|Không cấp xu hoặc vé. Cho phép thử lại|
|Slow test card denies hoặc approves|Chờ khi pending, khởi động lại không tự cấp. Chỉ cấp khi PURCHASED đã xác minh, từ chối nếu hủy|
|Test card always approves|Đúng +100 hoặc +500 xu, +1 hoặc +5 vé theo SKU. Không cộng hai loại|
|Sai package, sai người, đổi tài khoản khi có callback, sai SKU, quantity khác 1|Từ chối và giữ dữ liệu độc lập|
|Hết dung lượng hoặc đóng trước khi ghi|Không xác nhận, đồng bộ lại khi phục hồi|
|Đóng sau grant trước confirm, callback lặp hoặc hai máy cùng lúc|Một grant bền vững, retry chỉ tiếp tục đối soát|
|Consume lỗi, mất phản hồi hoặc đóng sau consume|Đối chiếu journal với máy chủ. Chỉ mua lại sau xử lý thành công. Không tái cấp từ lịch sử|
|Hoàn tiền trên đơn thử|Đối soát máy chủ, không trừ nhầm xu tự kiếm hay cộng lại đơn đã hoàn|
|Dùng vé và xu, tiếp tục hoặc chọn phép, khởi động lại lúc kích hoạt|Trừ đúng một lần, hoàn đúng một lần nếu chưa áp dụng, giữ cờ assisted. Không bắt buộc mua để chơi|

Theo dõi cả cửa sổ tự hoàn tiền rút ngắn của [license testing](https://developer.android.com/google/play/billing/test). Dừng nếu hộp thoại không xác nhận phương thức thử. Kiểm tra trạng thái đơn trong Play Console thay vì suy diễn từ UI game.
