# GBA-09 · Bàn giao Tech Lead · Xuân Phú Quý

**Cập nhật F2** • [Kết quả mới và cách tái tạo](GBA09F2.md) thay thế số liệu cũ ở bảy màn 5, 6, 10, 12, 15, 17, 18. Ba Boss cần 10, 13 và 16 lượt tối thiểu. Với các màn 3 và 8, chiến thuật ngẫu nhiên thắng 5/6 và 4/6. Cần đo với người chơi trước khi kết luận về độ khó. Màn 11 cần theo dõi thêm vì các chiến thuật tham lam đều qua cả sáu seed.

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

## Kết quả đợt kỹ thuật · 24/12/2026

**Phạm vi đã chứng minh.** Unity Editor 6000.3.28f1 chạy từng chiến thuật trên host riêng, cùng bộ seed, cùng ngân sách và cùng chiến thuật tìm góc số 2. Mỗi dòng ở [bảng 90 tổ hợp](evidence/GBA09_BALANCE.csv) ghi cả ba kết quả, lượt đã dùng, lượt còn, số lần đổi, phép và combo. 270 lần chơi ban đầu và 90 lần phát lại đường thắng chuẩn trong tiến trình mới. Mô phỏng ở 60 Hz với hệ số thời gian 2. Đối chiếu từng dòng, gồm màu đạn, góc, ô bám, số lần nảy, trạng thái trước và sau cú bắn, lượt và kết quả. Đã giữ kết quả thua và mã thoát của các lần đối chứng.

| Seed | Đủ kỹ năng | Chỉ thêm đổi bóng | Chỉ bóng hiện tại | Phát lại khớp |
|---|---|---|---|---|
| 17 | 18/18 | 18/18 | 13/18 | 18/18 |
| 97 | 18/18 | 18/18 | 14/18 | 18/18 |
| 509 | 18/18 | 17/18 | 14/18 | 18/18 |
| 2027 | 18/18 | 17/18 | 16/18 | 18/18 |
| 7919 | 18/18 | 18/18 | 16/18 | 18/18 |
| Tổng | 90/90 | 88/90 | 73/90 | 90/90 |

519 cú bắn của nhóm chuẩn, 202 lần đổi bóng, 104 lần dùng phép gồm 53 combo. Không cần mua booster. Không có chuỗi thắng chuẩn dưới 3 cú. Seed 1729 của đợt trước có 18/18 đường thắng riêng. Không cộng nó vào so sánh đối chứng.

| Điểm cần xem | Số đo và hành động |
|---|---|
| 1, 4 · Dọn sạch | Mỗi màn chỉ thắng 1/5 khi cố định đạn, đạt 5/5 khi cho đổi. Đã thay lời nhắc mở màn trong EN/VI, chỉ đúng nút mũi tên. Theo dõi người mới có tìm được nút và thực sự dùng hay không. |
| 3, 8 · Chính xác | Cả 10 lượt chơi đủ kỹ năng đều kết thúc sau 3 cú. Tách vai trò màn 3 hướng dẫn, cân nhắc thay góc tiếp cận ở màn 8 nếu người thật cũng vượt dễ. |
| 6, 12, 18 · Boss | Trung vị cùng là 3 cú. Khoảng dao động lần lượt 3–6, 3–5, 3–9. Kiểm tra người chơi có thấy cơ chế giáp và phản công trước khi thắng. Không tăng HP theo tỷ lệ thắng solver. |
| 9, 16 · Dọn sạch | Chỉ hai thất bại khi được đổi bóng nhưng không phép, lần lượt seed 509 và 2027. Màn 16 seed 509 thắng đúng lượt 17 khi có phép. Giữ độ khó để thử nghiệm. |
| 5, 11, 14, 17 · Đua giờ | Trung vị 7, 6, 9, 11 cú. Thời gian suy nghĩ và thao tác tay trên điện thoại chưa được mô hình hóa. |

Chênh lệch giữa hai nhóm là quan sát của các chiến thuật có lựa chọn khác nhau, không chứng minh bắt buộc dùng phép hay người thật có cùng tỷ lệ thắng. Giữ nguyên 18 layout, RNG và ngân sách. Ưu tiên quan sát người thật ở 1, 4, 8, 16 và 18 sau khi có bản thử.

### Google Play và luồng tiền

- Host thử nghiệm riêng ghép TetPlay vào PlayCatalog và VillageScreen. Tết có một sản phẩm NonConsumable. Bốn sản phẩm tiêu hao giữ luồng cũ. Người chơi chọn Google Play, khôi phục hoặc tải giá, xem giá địa phương và xác nhận trước khi gọi Play. Luồng tự khôi phục chỉ tiếp tục nếu Play Games đã xác thực.
- Mở bán cần có metadata đúng loại, danh tính còn hiệu lực, kết quả truy vấn đơn, giá chưa đổi và không có trạng thái cần đối soát. Hoãn thanh toán không cấp quyền. Đơn được xác minh cục bộ bằng chữ ký, package, SKU, tài khoản ẩn danh, token và số lượng. Ghi biên nhận vào thư mục thử riêng theo tài khoản, đọc lại trước khi xác nhận với Play. Không chuyển đơn sang ví tiêu hao.
- Sau cài lại, nạp metadata rồi đọc kho đơn còn hiệu lực. Biên nhận cục bộ chỉ dùng cho đúng tài khoản. Nếu quyền đã lưu nhưng Play không trả đơn, kiểm tra quyền lần hai. Khi Play báo NotEntitled trên cùng phiên xác thực, tạm ngừng quyền, khóa mua lại chờ khôi phục. Unknown hoặc lỗi mạng không phải bằng chứng mất quyền. Không tự xóa sao hoặc xu. Không bảo đảm nhận diện mọi hoàn tiền khi offline.
- Đã kiểm tra mô phỏng lỗi đĩa, dữ liệu hỏng, đơn lặp, đổi tài khoản, mất quyền, khôi phục và lỗi mạng. Chưa xác minh callback hoặc thẻ thử từ Google Play. Chưa có xác minh phía máy chủ. Chưa mở bán gói nhiều chương, chưa áp ưu đãi thật. Cấu hình thử tách khỏi Production và không chuyển sang ví thật.

### Trước lần phát hành thử tiếp theo

1. Chốt quyền dùng art trong bản thử và thời gian sự kiện. Chỉ dùng bộ tham chiếu riêng để kiểm tra cục bộ khi chưa rõ quyền.
2. Trong Play Console đúng ứng dụng, xác nhận ID sản phẩm một lần, phương án mua, thị trường, giá từng vùng và tester có quyền. Không bán dưới dạng vật phẩm tiêu hao. Xác minh lại versionCode trống và chỉ ký, tải, phát hành Internal khi có quyền cho bản mới.
3. Trên bản Play-installed ngoài lịch miễn phí, kiểm tra tài khoản A chưa sở hữu, giá thật, hủy, thẻ thử, chậm xác nhận, gián đoạn trước và sau lưu. B chưa mua phải không có quyền. Quay lại A, cài lại, thử hoàn tiền và truy vấn lỗi. Nếu không có thẻ thử, dừng trước bước thanh toán.
4. Chỉ quyết định phát hành khi kiểm tra được hành vi sau hoàn tiền, lỗi tài khoản, trạng thái bán và không mua trùng. Đánh giá yêu cầu xác minh tin cậy phía máy chủ riêng với Owner, không mở dịch vụ tính phí trong đợt này.

### Tài liệu đã đối chiếu

- Unity IAP 5.6.2 trong host, đặc biệt GooglePurchaseConverter.cs, GooglePlayCheckEntitlementUseCase.cs, CrossPlatformValidator.cs và StoreController.cs. Google Play trả giao dịch đã mua và đã xác nhận của sản phẩm không tiêu hao dưới dạng ConfirmedOrder. Xử lý riêng DeferredOrder và PendingOrder.
- Unity IAP [set-up-in-app-purchasing.md](https://docs.unity.com/en-us/iap/set-up-in-app-purchasing.md), [code-catalog.md](https://docs.unity.com/en-us/iap/code-catalog.md), [purchases.md](https://docs.unity.com/en-us/iap/purchases.md), [restore-purchases.md](https://docs.unity.com/en-us/iap/restore-purchases.md), [receipt-validation.md](https://docs.unity.com/en-us/iap/receipt-validation.md).
- Quy trình công cụ gồm pre-check.md, api-notes.md, build-run-test.md và common-workflows.md. CLI 1.4.0 không có phiên Pipeline trực tiếp. Dùng Unity batch Editor riêng với log và mã thoát cho từng bài.
