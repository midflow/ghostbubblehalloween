# Ghost Bubble Adventure · Quyền riêng tư và bộ nhớ quảng cáo

> Bản ghi lịch sử. Quyết định mới về đỉnh RAM và điều kiện nghiệm thu nằm trong [báo cáo phục hồi](GBA08_AD_RECOVERY.md).

24/12/2026 · **Chưa đạt RC**

Owner xác nhận game đang chờ phát hành và chưa có giao dịch thật. Đã dừng đối soát đơn sandbox cũ và bỏ khỏi điều kiện RC. Không đọc lại giao dịch, sửa ví thử hoặc bỏ cơ chế giữ khoản chưa xác nhận. Thay đổi này không miễn kiểm tra an toàn đối với giao dịch mới.

## Thay đổi và kết quả

- Trước khi sửa, mở lại Quyền riêng tư khi không cần biểu mẫu khiến trạng thái SDK về idle. Shop chỉ chấp nhận ready hoặc permitted nên có thể bỏ qua quảng cáo sau khi người dùng xem cài đặt. Bài hồi quy JVM tái hiện lỗi. Bây giờ chỉ khôi phục trạng thái sẵn sàng sau phản hồi hợp lệ và khi canRequestAds cho phép. Settings không tự tải quảng cáo.
- Khi hệ điều hành báo thiếu bộ nhớ, game bỏ qua lần tải banner hoặc quảng cáo chuyển cảnh mới, kiểm tra lại trước khi trình chiếu toàn màn hình và cho phép thử lại video thưởng. Có thông báo tiếng Việt và tiếng Anh. Không cắt video đã phát, không cấp vé khi chưa nhận thưởng. Chỉ báo hệ thống không phải giới hạn PSS theo ứng dụng. [Android ActivityManager.MemoryInfo](https://developer.android.com/reference/android/app/ActivityManager.MemoryInfo)
- **PASS trong phạm vi đã chạy**. 62 kiểm tra PlayIntegration, 11 GBA08, 10 MemoryLab, 2 RewardProbe. Các bài JVM chạy phương thức của cầu nối với SDK mô phỏng, gồm lỗi biểu mẫu, trạng thái chưa rõ, quyền yêu cầu quảng cáo thay đổi, callback cũ, bộ nhớ thấp và thử lại. Không ép Samsung vào trạng thái thiếu bộ nhớ.
- Samsung SM-G998B đã cài đè đúng bản Guest QA riêng, đối chiếu SHA sau khi cài. Luồng thực tế Settings → Privacy → Ad privacy choices trả về không cần biểu mẫu. Bật quảng cáo mẫu trong Shop rồi chọn Video. Log ghi nhận khởi tạo SDK, phát, nhận thưởng, đóng, trở lại ứng dụng và một vé xem thử. Sau khi tắt mẫu, Shop hiển thị 50 xu, 0 vé. Đã trở về trang chủ Christmas với nút Resume.
- **NOT_RUN** với biểu mẫu UMP thật bắt buộc, đồng ý, từ chối và sửa lựa chọn. Hai thông báo EEA và Mỹ ở trạng thái nháp trong lần kiểm tra gần nhất. Không thay đổi cấu hình AdMob. Cần môi trường có thông báo được phân phối để kiểm tra các nhánh này. [Hướng dẫn UMP](https://developers.google.com/admob/android/privacy)
- Không build AAB, không thay đổi Internal 14, Production 11, cấu hình ký, giá hoặc gói phát hành. Không mua, không dùng quảng cáo thật hay dịch vụ trả phí. Không chạy lại gameplay và IAP đã nghiệm thu. Chưa có bằng chứng mới về xác minh mua hàng từ nguồn tin cậy hoặc thu hồi xuyên thiết bị.

## Thử nghiệm trên Samsung

Mục tiêu là xác định liệu chỉ giảm tài nguyên Unity có đủ để đạt trần 350 MiB khi xem video. Đo hai lượt liên tiếp trong cùng tiến trình Android không chứa Unity, sau đó một lượt trong game Guest. Dùng cùng máy, cùng đơn vị quảng cáo mẫu, Mobile Ads 25.6.0 và UMP 4.0.0. Không thay đổi độ phân giải hay chất lượng hình ảnh. Ứng dụng đo dùng GuestAds của 90d56bd, trước sửa UMP và bảo vệ thiếu bộ nhớ. Bản game QA mới đã có hai thay đổi đó. Không thấy thông báo bộ nhớ thấp trong lần chạy.

Ghi PSS tiến trình bằng dumpsys meminfo. Mốc bắt đầu là mẫu đầu trước khi yêu cầu quảng cáo. Tách phần đang hiển thị trước callback earned và phần từ earned tới dismissed. Cột sau đóng là mẫu đầu tiên từ 30 giây trở đi. Graphics là thành phần tại đỉnh. Đơn vị MiB, số liệu gốc trong ZIP dùng KiB.

| Phiên | Mẫu | Đầu | Đỉnh trước thưởng | Đỉnh sau thưởng | Graphics tại đỉnh | Sau đóng 30 giây | Mẫu trên 350 |
|---|---:|---:|---:|---:|---:|---:|---:|
| Android riêng, lần 1 | 60 | 65,84 | 236,83 | 439,19 | 292,59 | 145,11 | 1 |
| Android riêng, lần 2 | 54 | 145,11 | 252,16 | 428,42 | 293,11 | 151,11 | 2 |
| Unity Guest Christmas | 52 | 212,05 | 424,22 | 585,65 | 329,75 | 300,49 | 16 |

**FAILED**. Cả ba đỉnh đều rơi vào khoảng 0,47–0,95 giây sau callback thưởng. Ngay cả lúc chưa nhận thưởng, game cũng đã vượt 350 MiB. Có thể tái hiện đỉnh vượt ngưỡng khi không chạy Unity. Không có cơ sở hứa đạt 350 MiB chỉ bằng dọn ảnh hoặc giảm tài nguyên game. Trạng thái sau 30 giây là Shop QA, không dùng để đánh giá hiệu năng gameplay dài hạn.

**Giới hạn**. SDK chọn mẫu Flood-It! cho ứng dụng đo và Google Ads cho game. Cùng video người dẫn nhưng khung và màn cuối khác nhau. Không trừ hai giá trị để suy ra chi phí riêng của Unity. Số dòng SurfaceView không phải số bộ đệm. PSS không gộp các tiến trình khác. Chưa cô lập WebView, driver hoặc bộ giải mã. Chưa đủ dữ liệu kết luận rò rỉ. Không tự điều chỉnh ngưỡng nghiệm thu.

**Hướng xử lý**. Dùng dữ liệu tái hiện màn cuối để đánh giá thay đổi SDK hoặc cấu hình nội dung quảng cáo được hỗ trợ. Chỉ chấp nhận khi đo lại toàn bộ chu kỳ. Trước khi lên RC cần giải quyết ngân sách bộ nhớ hoặc có quyết định ngoại lệ riêng và hoàn tất kiểm tra UMP trên môi trường phù hợp. Không cần quyền Publisher để xử lý đơn thử cũ.

## Đóng gói

Guest QA 2.0.0 (12) · com.midflow.ghostbubble.qa · ARM64 IL2CPP GLES3 · 52.423.719 byte · SHA-256 `c2abbfffa766c6b8875150a772ff1369a8dc516cba2e5007abc27e63659ebe9d`. Build, kiểm tra chữ ký, căn chỉnh 16 KiB và kiểm tra nội dung APK đạt. Không dùng gói này để phát hành hoặc thanh toán.

Lỗi ban đầu trong ứng dụng đo độc lập đã được xử lý. Manifest thiếu tiền tố android và R8 loại thành phần cần cho Room. Build sau giữ lớp WorkDatabase và khởi động được. Đã gỡ ứng dụng đo tạm theo SHA. Khi cài game, script đầu ghi trạng thái so sánh không đáng tin do biến path của zsh. Đã chạy kiểm tra riêng trên APK thực sự cài và xác nhận đúng chuỗi SHA-256 phía trên. Xem Tools/MemoryLab/README.md để tái hiện. Không có workflow CI trong checkout này.
