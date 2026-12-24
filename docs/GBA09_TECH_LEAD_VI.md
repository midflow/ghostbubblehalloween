# GBA-09 · Bàn giao Tech Lead · Xuân Phú Quý

## Quyết định và phạm vi

Mốc khôi phục cd736ad, trên nhánh codex/gba-09-seasonal-worlds, PR nháp #4. Production 11 và Internal 14 giữ nguyên. Không tạo SKU thật, đổi khóa ký, phát hành, mua thử bằng tiền thật hoặc mở dịch vụ tính phí. Tết Việt Nam kết hợp fantasy là chương đầu tiên. Halloween và Christmas dùng chung kiến trúc ở GBA-10 và GBA-11. Đọc [Master Plan](MASTER_PLAN.md), [quy cách art](artwork/GBA09/START_HERE_VI.md) và [hướng dẫn build](artwork/GBA09_RUNTIME.md).

Người chơi giữ Original miễn phí. Giao diện Tết là lựa chọn có thể từ chối. Khi vào màn sự kiện chỉ đổi theme tạm thời. Mỗi kỳ nghỉ mở toàn bộ chương cũ và mới của mùa, kể cả người chưa mua. Đề xuất kỳ đầu từ 00h ngày 23/01 đến trước 00h ngày 20/02/2027 theo UTC+7. Xác định lại lịch từng năm. Qua mùa vẫn giữ tiến trình. Mua vĩnh viễn mở giao diện và toàn bộ nội dung chơi lại của chương đã mua. Nhiệm vụ ngày chỉ trả thưởng trong mùa. Không cấp quyền qua xu hoặc quảng cáo. Bán riêng chương mới dù người chơi chưa có chương cũ. Trọn bộ có danh sách chương cố định. Chủ cũ chỉ thấy ưu đãi hợp lệ cho phần còn thiếu.

## Hiện trạng trước đợt này

- 18 màn, ba khu vực, Boss 6/12/18, 12 kỷ vật, ba nhiệm vụ ngày. Dữ liệu Tet2027.txt và ChapterProgress tách khỏi campaign. Unity đã phát lại 95 cú bắn thắng trên seed 1729. Guest Android 15 đã xác nhận đổi theme, thắng lượt cuối, +8 xu, mở màn 2 và giữ Hoa mai sau khởi động lại. Đây là bằng chứng chức năng trên một cấu hình.
- SeasonWorld và SeasonLibrary phân tách lịch, quyền vĩnh viễn, báo giá và sự hiện diện của tài nguyên. Chưa có đường đi từ đơn Google Play tới quyền Tết. PlayCatalog hiện chỉ nhận bốn sản phẩm tiêu hao. Dùng thẳng PlayWallet cho theme sẽ trộn đơn với số dư, không thể khôi phục đúng khi cài lại.
- Hình tạm dùng 49 slot GBA-06D2 trong host Guest. Gói Design gồm 79 ảnh tham chiếu. Đợt A có 52 PNG, đợt B có 37 PNG. Mọi hình cần nguồn và quyền công bố. Ưu tiên đóng gói sẵn, tải riêng là bước sau khi đo dung lượng và có bộ hình đạt chuẩn.

## Thực thi và điều kiện chuyển bước

| Hạng mục | Phụ trách | Đầu ra và điều kiện nghiệm thu |
|---|---|---|
| Đa seed | Gameplay và QA | Giữ seed 1729. Thêm 17, 97, 509, 2027, 7919 trên cùng 18 màn. Chiến thuật chuẩn được dùng đổi bóng và phép kiếm được. Chạy đối chứng hạn chế không đổi bóng, không phép. Lưu thất bại, giới hạn, số lượt, replay và lệch va chạm. Tách tỷ lệ thắng lần đầu khỏi thắng sau đổi chiến thuật. |
| Thẩm định độ khó | Game Design và Gameplay | Cờ đỏ nếu thắng dưới 3 cú, không tìm được đường thắng, sai lệch góc hoặc trạng thái, hoặc thường xuyên sát giới hạn. Xem riêng Boss và Đua giờ. Đánh giá khả năng người chơi nhận biết điều kiện thắng. Không tăng lượt, hạ ngưỡng hay đổi seed để làm đẹp báo cáo. |
| Mua vĩnh viễn | Platform | Unity IAP 5.6.2. Một StoreController, một SKU không tiêu hao đề xuất gba_tet_2027. Giá Google Play theo vùng. Cấm mua lặp, kiểm tra lại giá, tài khoản và SKU ở thao tác cuối. Dùng luồng riêng cho quyền, không ghi xu, vé, lượt hoặc điểm. |
| Lưu và khôi phục | Platform và Save | Gắn tài khoản đã xác thực. Xác minh từng đơn, phân biệt pending với deferred. Ghi quyền bền vững trước xác nhận. Phát lại callback an toàn. Cài lại phải phục hồi từ đơn còn hiệu lực. Lỗi tải không phải thu hồi. Xử lý hoàn tiền với nguồn đủ thẩm quyền. Đổi tài khoản phải bỏ hiệu lực dữ liệu cũ ngay. |
| UI | Client | Trong và ngoài mùa đều giải thích quyền, trạng thái cửa hàng và khôi phục bằng EN/VI. Không báo đã mua khi chỉ được chơi miễn phí. Tắt nút khi thiếu giá, chưa tải đủ, chờ thanh toán hoặc mất kết nối. Không tự bật hộp thoại mua. |
| Mỹ thuật | Design Agent và Client | Duyệt một màn gameplay, năm miệng hũ, trang chủ và bảng màu trước. Kiểm tra hai đợt bằng tet_art.py, sau đó so bố cục, alpha, chồng lớp, EN/VI, hỗ trợ màu và giảm chuyển động. |
| Bản thử Play | Release và QA | Khi có phép riêng, tạo sản phẩm không tiêu hao và bản Internal có tài nguyên đã duyệt. Chỉ tài khoản license tester với thẻ thử. Kiểm tra hủy, deferred, mất mạng, chết tiến trình sau ghi quyền, cài lại, đổi tài khoản, hoàn tiền. Không tự phát hành. |
| RC | Tech Lead | Chỉ chuyển khi đủ art, kiểm thử thiết bị thật, thu hồi quyền đúng, không cấp trùng, không sai replay, không crash. Giữ mục tiêu gameplay 300 MiB, đánh giá phục hồi sau quảng cáo, đo 60 FPS trên máy tham chiếu. |

## Rủi ro và khôi phục

Không dùng Play Games làm bằng chứng thanh toán. Tách dữ liệu thử và dữ liệu thật. Biên nhận xác minh phía thiết bị không phát hiện được mọi hoàn tiền ngoại tuyến. Không dùng cache không ràng buộc tài khoản. Dừng bán khi dữ liệu không chắc chắn, giữ nguyên quyền đã xác minh nếu chỉ lỗi mạng. Không để mất quyền đã mua khi tắt bán. Nếu bản thử lỗi, giữ nhánh phát hành hiện tại, bảo toàn bộ nhớ giao dịch, không hạ schema hoặc xóa dữ liệu. Bản Guest không chứa checkout thật. Khi có nhiều chương mới cấu hình gói và ưu đãi thật, không tự tính giá hiển thị.

## Tiêu chí sản phẩm

Theo dõi tỷ lệ vào sự kiện, qua khu đầu và hoàn thành chương, số lần thử trung vị theo màn, tỷ lệ mua sau khi đã chơi, tỷ lệ phục hồi thành công và khiếu nại cấp trùng. Chỉ thu thập sau khi rà soát quyền riêng tư. Chưa có dữ liệu người chơi để dự báo doanh thu. Ưu tiên chơi miễn phí đủ nội dung, không thay đổi độ khó để ép mua.
