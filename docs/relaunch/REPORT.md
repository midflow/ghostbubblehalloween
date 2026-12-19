# GB-RELAUNCH-01 · WAITING_OWNER_CONFIGURATION

**Đã xác minh bản ký upload.** Play Console đang mở bản nháp Internal testing của Ghost Bubble Adventure. Owner tự tải AAB lên. Chưa có xác nhận của Play về package, phiên bản, chữ ký phân phối, cài đặt hoặc quyền Production. Không sửa Console.

## Phiên bản

Giữ Draft PR #2 để bảo toàn lịch sử và review. Checkpoint f4ea8b50355168d3b029eff69d05734b3bac4a08. Runtime bc1e5bbba857cd408735ded7ae8f7f2aff6e26df. Unity 6000.3.28f1, com.midflow.ghostbubble, 2.0.0 (1), ARM64 IL2CPP, Android API 36, GLES3, R8. Development và Script Debugging tắt. Dùng cùng hình ảnh Glossy đã duyệt, direct backbuffer và cấu hình bộ cấp phát. Tên Play là Ghost Bubble Adventure. Bản thử nội bộ giữ tên cài đặt Ghost Bubble Halloween Shooter.

- APK 44.600.261 byte. SHA-256 ab01c8d527989ab5cf2de5791468c9cc9193a17766c4148f1cdf246edd5bb672. Ký QA, hỗ trợ đo riêng bằng -qaMemory. Kiểm tra signer, 16 KB zipalign, ba native lib, quyền, provider, Games, UMP, Ads mẫu và Billing. Không dùng APK này để tải lên Play.
- GhostBubble-Upload-Signed.aab · 44.349.290 byte. SHA-256 4e7ba648395b3ad9e8bd6b6eb342a55cd3dec212b693b9d6ac211f13fdcfdb1c. jarsigner xác nhận chữ ký. Chứng chỉ khớp PEM công khai và alias ghostbubble. Cảnh báo chứng chỉ tự ký và thiếu dấu thời gian. Kiểm tra bundletool, manifest, ELF, ZIP và tách tín hiệu QA đạt. 541 mục ngoài META-INF trùng nội dung bản chưa ký a27585790e768db9cb1979b22e1e99dfdc46e5ce2b4f7ce76b9685ee26e4eab3.
- LEGACY_SIGNING_RECOVERY_CLOSED_BY_RELAUNCH. Cài song song hai package trên máy ảo. Không gỡ, đọc hoặc di chuyển dữ liệu ứng dụng cũ. Không hứa chuyển save hoặc mua hàng. OWNER_APPROVED_AI_ARTWORK. Quyền nhạc nền, 22 âm thanh, nội dung kế thừa và thông báo SDK bên thứ ba vẫn cần đối chiếu riêng với hồ sơ gốc trước phân phối.

## Kiểm chứng

1. Phát hiện sao chép Library giữa dự án khiến 121 cảnh báo tham chiếu trong smoke, timeout map và 223 cảnh báo khi dựng APK đầu. Máy ảo xác nhận thiếu script. Loại APK này. Tạo lại Library từ nguồn trong host sạch, không đổi GUID, luật hoặc deadline. Không còn cảnh báo này trong hai export. Smoke, 6 phép và 21 tổ hợp có kiểm soát, replay màn 41 và 32 ở 3 seed đạt 86 cú, 6 thắng. Đã thêm kiểm tra dừng khi export có script thiếu.
2. Kiểm tra cấu trúc 99 XML, 150 route campaign seed 1729, 30 Precision, 30 Rescue, 15 Boss, 60 lần chuyển Wave, 20 Time Attack và 20 Clear All mỗi loại ở 3 seed. Kiểm tra luật áp lực, Flame, hàng mới, Continue, hỗ trợ, tài nguyên, checkpoint. Đây là phạm vi Unity Editor. Không suy ra mọi seed hoặc độ khó do người chơi đánh giá.
3. 53 kiểm thử Python đạt. Unity SDK host offline kiểm tra journal, tách tài khoản và báo cáo mô phỏng. Sửa điều kiện gửi điểm khi hồ sơ thay đổi hoặc chờ kiểm tra hoàn tiền. Thêm kiểm tra tùy chọn mua tương thích với Unity IAP 5.6.2. Mô phỏng 58 Restart chỉ kiểm tra công cụ.
4. GBQA Android 15 ARM64, airplane mode, 720×1600 và 720×1280. Chơi màn 1, !, Back, Pause, Save & Home, buộc đóng, mở lại, Resume. Sau cú đầu có 450 điểm, 3/6 sao, 24 lượt. Cú 2 bắt đầu đúng BCC2C14C và còn 23 lượt sau bắn. Chuyển EN sang VI, mở lại vẫn là VI. Kiểm tra Collection, Shop, truy vấn giá offline, Modes, hàng mới Survival, một Restart, Rescue. Các ảnh là mẫu theo từng luồng, chưa phủ toàn bộ tổ hợp. Máy ảo 16 KB riêng xác nhận getconf PAGE_SIZE = 16384 và cú đầu tái hiện cell 48, BCC2C14C. Cả hai máy ảo đã đóng.
5. Chưa chạy Xiaomi, chưa đánh giá RAM Release hoặc 20 phút, 50 Restart, 59 FPS, median <250 MiB hoặc phục hồi 10 video. Không dùng kết quả emulator thay máy thật. Không lặp tối ưu Development. Còn phải kiểm tra chênh lệch aim cũ và xác minh các cú bắn chuẩn trước khi đo.

## Phụ thuộc và phần kỹ thuật mở

- Chờ Play xử lý upload và kiểm chứng bản cài từ track nội bộ. Không dùng fingerprint QA cho OAuth bản cài qua Play. Đối chiếu Play App Signing sau lần tải đầu tiên. Chưa có kết quả cập nhật qua Play.
- Bản Guest chứa SDK và giữ offline. Không có credential PGS, Games provider khởi tạo tự động được loại trong Guest. Cần kết nối profile có định danh, kiểm tra hàng đợi bền vững, đổi tài khoản, lựa chọn chuyển Guest và xung đột trước khi bật ghi Saved Games. Đọc/ghi cloud hiện trả Offline.
- IAP không mở checkout. Unity cảnh báo thiếu Google Play license key trong dự án chưa liên kết Unity Cloud. Bốn giá chưa được xác minh. Cần xác minh giao dịch tin cậy, xử lý hoàn tiền và kiểm thử sandbox bằng tài khoản thử. Không triển khai backend hoặc gọi giao dịch thật.
- Dùng mã quảng cáo mẫu, banner tắt. Chưa cấu hình tài khoản AdMob mới, UMP thực tế và chu kỳ nhận thưởng trên candidate. Chưa phát quảng cáo thật. Không có chi phí. Cần khớp hành vi SDK với Privacy Policy, Data safety, đối tượng và URL công khai trước khi gửi.
- Không merge, không phát hành, không dùng hosted runner. REMOTE_CI_NOT_RUN. Xem manifest ZIP để đối chiếu HEAD, runtime và nguồn bằng chứng.
