# GBA-09H · Xuân Phú Quý · Internal 15

**Sẵn sàng để tải lên kênh thử nội bộ sau khi kiểm tra mã phiên bản trống. Chưa phát hành.** Bản ký này thay thế bản 15 thử cục bộ chưa ký. Không dùng AAB này cho Production. Giữ nguyên Production 11 và Internal 14. Không có thay đổi trên Play Console.

| Nội dung | Giá trị |
|---|---|
| Gói | com.midflow.ghostbubble · 2.0.0 (15) |
| Bản nền | b2d4816 · G2 |
| Kích thước AAB ký | 75.671.920 byte |
| SHA-256 | af8c643efc9d4c914b5bdfbb236bb448999a5a32fa42a373838627a648a80fe6 |
| Cấu hình | ARM64 IL2CPP GLES3, target 36, Unity IAP 5.6.2, Billing 9.0.0 |
| Dịch vụ | Games v2 22.1.0, UMP 4.0.0, Ads 25.6.0 với ba vị trí thử |

## Quyền sở hữu

Từ Tết, mở Google Play hoặc Mua hoặc khôi phục. Chọn Khôi phục để đăng nhập Play Games và tải lại giá. Giá của gói mua một lần chỉ xuất hiện sau khi Play trả dữ liệu hợp lệ và hoàn thành kiểm tra kho đơn. Giao diện nhận biết báo giá đến muộn, bị rút hoặc thay đổi. Nút tiếp tục kiểm tra lại báo giá trước khi mở Play.

Sản phẩm gba_tet_2027 mở chủ đề và quyền chơi lại chương 18 màn quanh năm theo tiến trình. Không cấp xu, không mở trước các màn bị khóa, không bao gồm chương tương lai. Trong kỳ miễn phí từ 23/01 đến hết 19/02/2027 theo giờ Việt Nam, quyền truy cập mùa lễ độc lập với quyền đã mua. Hồ sơ giữ nguyên sau mùa. Bốn sản phẩm tiêu hao dùng ví thử riêng.

Bản Internal lưu lại biên nhận theo tài khoản sau kiểm tra cục bộ, đọc lại trước khi xác nhận với Play. Không dùng lỗi mạng để kết luận thu hồi. Bản này không có xác minh phía máy chủ. Không giả định dữ liệu thử tự chuyển thành quyền mua Production.

## Bằng chứng cục bộ

- 11 kiểm tra GBA08 và 65 PlayIntegration đạt. Unity chạy SeasonStoreChecks trong host Android riêng, mô phỏng đơn trùng, sai tài khoản, khôi phục, thu hồi, lỗi ghi, tệp hỏng và thay đổi trạng thái giá. Không có giao dịch Play.
- 94 sprite có GUID riêng và đủ metadata. Export xác nhận 150 màn campaign, Original và Christmas. Mã C++ sinh ra trả false cho cả ba hàm mở thử Tết, Rescue và phong ấn.
- Đã kiểm tra bundletool, chữ ký JAR, chứng chỉ upload hiện có, manifest, payload, quảng cáo mẫu, cấu hình UMP, bốn SKU tiêu hao, đường mua Tết và build ID của ba thư viện. Cảnh báo readelf về bảng động của tệp symbol được giữ trong log, cả ba bảng ký hiệu và build ID đều đạt.
- Không chạy lại bài Samsung của G2. Chưa kiểm tra bản 15 do Play phân phối, màn hình mua thực tế, UMP bắt buộc hoặc khả năng phục hồi quảng cáo trên máy thật.

## Samsung · Internal 15

Phiên bản 15 đã phân phối qua Internal Testing và đã được Samsung cài từ Play. Sản phẩm Tết đã hoạt động với giá Việt Nam 29.000 ₫. Owner thấy giá trên Xiaomi. Samsung báo Price unavailable và log ghi missing order ở bước đọc kho đơn. Bản sửa tách điều kiện mua của gói Tết khỏi một đơn tiêu hao thiếu xác nhận khi Play đã trả ảnh chụp kho quyền Tết mới và hợp lệ. Các đơn tiêu hao đang giữ nguyên. Nếu trạng thái cần rà soát, còn xác nhận đang chạy hoặc chưa có ảnh chụp quyền Tết hợp lệ, mua vẫn bị khóa. Giá từ Play có thể hiện riêng để phân biệt thiếu báo giá với việc mua tạm khóa.

AAB 15 đã phân phối vẫn chứa mã cũ. Bản thử tiếp theo cần mã phiên bản mới và lượt thử Play riêng để xác nhận hiển thị giá, thanh toán bằng thẻ thử, không cấp trùng và khôi phục. Cổng kiểm tra Production từ chối thêm dấu hiệu ví thử, biên nhận thử, nhãn thẻ thử và xem trước Tết. Cần chạy trên chính AAB Production dự kiến phát hành.

## Internal 16 · Samsung

Play Console xác nhận bản 16 hoạt động trên kênh nội bộ. Samsung SM-G998B cập nhật từ Play. Giá Tết 29.000 ₫ hiển thị và một đơn bằng thẻ thử luôn phê duyệt được cấp quyền. Google Play ghi rõ đơn không tính phí. Sau khi đóng và mở lại game, Khôi phục trả về Đã sở hữu quanh năm. Bản đồ hiển thị màn đầu có thể chơi. Bài này giữ dữ liệu ứng dụng.

Đã bật mẫu quảng cáo trên Samsung. Banner tải và hiện, video mẫu phát rồi trở về game có phản hồi một vé thử. Interstitial mẫu hiển thị và đóng được. Chưa kiểm tra UMP ở vùng bắt buộc, khôi phục trên bản cài sạch, các ad unit thương mại hoặc AAB Production mới. Play Console báo còn thiếu native debug symbols. Đã tạo ZIP symbol khớp cả ba thư viện.

## Điều kiện cho lần thử Play

1. Kiểm tra mã 15 còn trống, đối chiếu nhóm License testers. Bản nháp sản phẩm nằm trong GBA09_PLAY_DRAFT.json. Cần chốt giá và thị trường, dùng đúng ID mua một lần. Không tạo SKU thay thế hoặc đặt giá giả nếu thiếu dữ liệu.
2. Chỉ sau khi có quyền phân phối, tải đúng AAB ký lên Internal Testing. Giữ nguyên Production. Dùng tài khoản thử được phép cho Play, Billing và PGS. Không xác nhận nếu Play không ghi rõ thẻ thử.
3. Giữ dữ liệu bản trước, nâng cấp qua Play. Kiểm tra sao, vật phẩm, tùy chọn, tiến trình và đăng nhập. Ngoài mùa, thử hủy, chờ rồi mua bằng thẻ thử. Kiểm tra khởi động lại, cài lại, đổi tài khoản, khôi phục, hoàn tiền thử và kết nối gián đoạn. Không cấp hai lần hoặc chuyển quyền giữa tài khoản.
4. Kiểm tra UMP bắt buộc, từ chối, tùy chọn riêng tư, video thử, khôi phục gameplay và đổi theme. Chỉ đánh giá RC sau khi có kết quả.

## Tái tạo trên host riêng

Dùng Unity 6000.3.28f1 và môi trường Android đã chuẩn bị. SDK là host Play cục bộ, BASE là artwork G08, AB chứa hai thư mục A và B riêng. OUT là thư mục mới dưới Builds/G09. Không đưa dữ liệu ký hoặc artwork gốc lên Git.

```bash
bash Tools/GBA08/internal.sh "$SDK" "$OUT" "$BASE" "$BASE" "$AB"
python3 -B Tools/GBA09/check_import.py "$OUT/sdk" "$OUT/import.csv"
bash Tools/Signing/sign-upload.sh "$OUT/upload" --keychain
python3 -B Tools/GBA09/check_internal_tet.py "$SDK" "$OUT"
python3 -B Tools/PlayIntegration/NativeSymbols.py "$OUT/upload/GhostBubble-Upload-Signed.aab" "$OUT/native-debug-symbols.zip"
```

Tham khảo Unity IAP [Purchases](https://docs.unity.com/en-us/iap/purchases) và [Restore purchases](https://docs.unity.com/en-us/iap/restore-purchases).
