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

## Phân phối và kiểm tra Samsung · 24/12/2026

**COMPLETE_WITH_BLOCKERS** cho đợt Internal. Chưa đạt RC. Commit runtime d036640. AAB 2.0.0 (14) 55.006.191 byte, SHA-256 `7e00bfa2d16d69929ebd19c0ba724336e57bf87393a8dca24eaffe7b7acd7674`. Chứng thư upload khớp bản 11, 3/3 Build ID khớp symbol. Play Console xác nhận đã phát hành nội bộ lúc 04:56 giờ Việt Nam cho nhóm License testers hiện có (6 người), có ReTrace và native symbols. Cảnh báo AD_ID do gói mẫu không xin quyền này. Không sửa khai báo, signing hay Production 11.

- PASS cập nhật 13 → 14 qua Google Play trên Samsung SM-G998B. Giữ chữ ký, nguồn cài và thời điểm cài lần đầu. QA 12 vẫn tách riêng.
- PASS đăng nhập Play Games, tự tải bốn giá khi mở ví, nhận `GB_STORE fetch=missing order`. Ví thử hiển thị 100 xu, 0 vé với cảnh báo tạm giữ. Không cấp thêm. Chưa xử lý hồi tố khoản này. Không thử đơn mới hoặc thực hiện giao dịch thật.
- UMP trả về không cần biểu mẫu trên thiết bị này. Log xác nhận consent permitted trước sdk start. NOT_RUN nhánh bắt buộc biểu mẫu, chưa kiểm tra quyết định từ chối.
- PASS video mẫu gồm hai đoạn. Nhận callback earned, đóng về game và nhận đúng một vé xem thử. Đã tắt mẫu, ví thường vẫn 60 xu và 0 vé. Không kiểm tra cấp thưởng thật.
- FAILED PSS quảng cáo. 55 mẫu dumpsys meminfo trong một lượt, cộng hai mốc trước và sau. Đơn vị KiB của Android, cột đầu App Summary. RSS và SwapPss lưu trong ZIP.

| Mốc | PSS MiB | Java KiB | Native KiB | Graphics KiB | Private Other KiB |
|---|---:|---:|---:|---:|---:|
| Trước video | 248,71 | 5652 | 29152 | 59062 | 77644 |
| Cao nhất quan sát | 444,87 | 42128 | 52136 | 129289 | 147266 |
| Sau tắt mẫu | 323,65 | 38732 | 50916 | 68770 | 87932 |

Graphics và Private Other cùng tăng khoảng 68 MiB mỗi nhóm khi phát. Sau khi đóng, Java và Native vẫn cao hơn trước. Chưa tách chi phí SDK khỏi bộ giải mã. Bản 13 đo sau banner và interstitial với nội dung khác nên không dùng mức chênh làm bằng chứng cải thiện. Bước tiếp theo là đo cùng nội dung qua nhiều lượt, tách chi phí khởi tạo lần đầu, đối chiếu bộ đệm đồ họa và bộ nhớ sau khi đóng. Không kết luận rò rỉ từ một lượt.
