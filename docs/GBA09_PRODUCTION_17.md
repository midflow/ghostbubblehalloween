# GBA-09 · Ghost Bubble Adventure 2.0.0 · Production 17

Ứng viên phát hành cục bộ cho com.midflow.ghostbubble. Kiểm tra mã 17 còn trống trong App Bundle Explorer trước khi tải. Bản 16 trên Internal là mốc bằng chứng trên máy thật. Đợt này không thay đổi kênh phát hành trên Google Play.

AAB ký 75.661.980 byte. SHA-256 60152bec2beb08a389c74e8f405712afdd94bb22daeb27f99ba8dd459b464ba9. Đã kiểm tra manifest, đơn vị quảng cáo, chữ ký, mã Tết, thành phần QA, 94 sprite và build ID của ba thư viện native. 76 bài kiểm tra công cụ đạt.

## Nội dung

- Bản dựng ARM64 IL2CPP, GLES3, target 36. Nhập 94 thành phần mỹ thuật Tết, giữ cấu hình gameplay và hồ sơ hiện có.
- Dùng ba đơn vị AdMob thương mại của ứng dụng đã cấu hình cho banner, interstitial và rewarded. Giữ UMP trước khi yêu cầu quảng cáo. Banner Shop chỉ hiện khi còn đủ chỗ, video nhận thưởng cần người chơi chọn.
- Sản phẩm một lần gba_tet_2027 dùng giá Play. Gắn quyền sở hữu với tài khoản đã xác thực và lưu biên nhận trước khi xác nhận giao dịch. Dữ liệu ví và biên nhận thử tách khỏi quyền thương mại. Phiên bản này xác minh biên nhận trên thiết bị. Không có đối soát độc lập qua Publisher API.
- Loại mã hiển thị các nhãn mở khóa QA, công cụ đo, menu quảng cáo mẫu, ví thử, mã quảng cáo mẫu và cấu hình phát triển khỏi bản dựng thương mại.

## Bằng chứng và điểm cần kiểm tra trước khi gửi duyệt

- Bản Internal 16 trên Samsung đã xác minh giá 29.000 ₫, đơn sandbox, khôi phục sau khởi động và ba định dạng quảng cáo mẫu. Kết quả đó không phải bằng chứng cho quảng cáo thương mại hoặc quyền sở hữu trên bản 17.
- Kiểm tra nâng cấp và khôi phục trên đúng bản 17 do Play phân phối bằng tài khoản License tester. Không xóa dữ liệu máy chính để thử cài sạch. Kiểm tra consent bắt buộc và tùy chọn quyền riêng tư khi phù hợp. Không bấm vào quảng cáo thật để tạo tương tác thử.
- Bổ sung native debug symbols khớp phiên bản 17 trong App Bundle Explorer và kiểm tra mapping đính kèm. Rà lại quảng cáo, quảng cáo ID và Data safety theo cấu hình SDK hiện hành. Giữ nguyên Production 11 tới khi Owner quyết định phát hành.
- Dùng [mô tả và ghi chú](GBA09_STORE_LISTING.md). Hai ảnh EN của bản đồ và màn đầu Tết chụp nguyên khung 1080 × 2400 trên Samsung với Internal 16 cùng nội dung hiển thị. Chúng không chứa nhãn hay lối mở QA. Giữ bộ ảnh VI, tablet và foldable hiện có cho đến khi có ảnh Tết tương đương.

## Tái tạo

Dùng host Production 11 và tệp cấu hình cục bộ đã xác minh, Unity 6000.3.28f1, bộ art G08 và bộ Tết A+B được duyệt. Dành tối thiểu 30 GB trống. Không lưu cấu hình ký, dữ liệu tài khoản hay gói mỹ thuật nguồn trong Git.

```bash
bash Tools/PlayIntegration/ProductionCommerce.sh "$SDK" "$OUT" "$CONFIG" "$BASE_ART" "$TET_ART"
bash Tools/Signing/sign-upload.sh "$OUT/upload" --keychain
python3 -B Tools/GBA09/check_production.py "$OUT/upload/GhostBubble-Upload-Signed.aab" "$CONFIG" "$JAVA_HOME/bin/java"
python3 -B Tools/PlayIntegration/NativeSymbols.py "$OUT/upload/GhostBubble-Upload-Signed.aab" "$OUT/native-debug-symbols.zip"
```
