# Google Play Games Services v2 · com.midflow.ghostbubble

**WAITING_OWNER_CONFIGURATION**. Bản Guest vẫn chạy ngoại tuyến. Bản này chưa có liên kết Play Games. Chỉ cấu hình thử nghiệm. Không bấm Publish game services. Tài nguyên của ứng dụng cũ không được tự động dùng lại.

## Một phiên cấu hình cho Owner

1. Mở [Play Console](https://play.google.com/console/), chọn ứng dụng mới. Vào Test and release → App integrity → App signing. Chép SHA-1 và SHA-256 ở **App signing key certificate**. Chứng chỉ upload và chứng chỉ bản QA cài thủ công khác với chứng chỉ này. Nếu chưa có, hoàn tất lượt tải AAB Internal testing trước.
2. Chọn Grow users → Play Games Services → Setup and management → Configuration. Bắt đầu thiết lập trò chơi, chọn dự án Google Cloud riêng cho ứng dụng mới hoặc tạo dự án miễn phí. Dùng tên Ghost Bubble Halloween Shooter, ngôn ngữ chính English (United States). Lưu cấu hình, ghi số dự án trò chơi. Bổ sung bản dịch Vietnamese (vi) cho trò chơi trước khi nhập thành tích.
3. Trong cùng dự án ở [Google Cloud](https://console.cloud.google.com/auth/overview), hoàn tất Google Auth Platform → Branding và Audience theo tài khoản, khai báo email hỗ trợ thực. Nếu ứng dụng OAuth ở Testing, thêm tài khoản thử trong Audience. Vào Clients → Create client → Android, đặt tên Ghost Bubble Play Internal, package **com.midflow.ghostbubble**, SHA-1 từ bước 1. Tại Configuration → Add credential → Android, liên kết đúng Android client vừa tạo rồi Save. Chỉ thêm client riêng cho bản QA cài trực tiếp nếu cần và đã kiểm tra SHA-1 APK. Không tạo web client hoặc gửi bí mật.
4. Mở Setup and management → Achievements → Import achievements. Chọn **PGS_ACHIEVEMENTS_IMPORT.zip** nằm trong owner_setup. Kiểm tra bản xem trước đủ 36 thành tích, 620 điểm, EN/VI rồi lưu nháp. Tất cả là Standard, Revealed, chỉ mở khi qua ngưỡng. Dùng biểu tượng mặc định trong đợt thử, kiểm tra yêu cầu biểu tượng trước phát hành. Nếu báo lỗi locale, thêm Vietnamese trước. Nếu tên trùng, dừng nhập và đối chiếu bản nháp hiện có. PGS_ACHIEVEMENTS.csv là bảng tham chiếu, không tải trực tiếp.
5. Mở Leaderboards → Create leaderboard. Dùng lần lượt sáu dòng PGS_LEADERBOARDS.csv, sao chép tên en và bản dịch vi, chọn Numeric, số lẻ 0, Larger is better. Để trống giới hạn tùy chọn. Lưu từng bảng. Campaign là điểm màn cao nhất, Orbit là kỷ lục Rounded. Survival dùng điểm sinh tồn và không dùng điểm Wave Run. Kiểm tra đủ sáu bảng trước khi xuất XML.
6. Mở Play Games Services → Testers. Dùng Add testers cho hai tài khoản thử riêng hoặc Release tracks → Add tracks → Internal testing. Chọn đúng người đã tham gia thử nghiệm ứng dụng. Quyền thử game và quyền truy cập Play Games được kiểm tra riêng.
7. Configuration → **Get resources** → Android. Lưu nguyên XML vào thư mục riêng ngoài Git. Ghi trong biểu mẫu Owner duy nhất số dự án, vị trí XML, hai fingerprint công khai và trạng thái tester. Agent đối chiếu tất cả 42 ID. Không cần nhập ID từng dòng. Không gửi mật khẩu, khóa, email tester hoặc access token.

## Agent · kiểm tra và nối Unity

Từ gốc repo, đặt GB_PRIVATE thành thư mục riêng ngoài repo, chứa Android.xml vừa xuất. PGS_RESOURCE_MAPPING.json ánh xạ slot sang tên XML dự kiến. Cột google_resource_id trống có chủ đích. Nếu tên do Play sinh khác, sửa bản sao riêng theo tên achievement và leaderboard trong hai bảng rồi kiểm tra lại. Đối chiếu thủ công cả thứ tự và ý nghĩa khi hai giá trị hợp lệ bị hoán đổi.

```sh
python3 -B Tools/PlayIntegration/CheckResources.py --xml "$GB_PRIVATE/Android.xml" --mapping docs/relaunch/PGS_RESOURCE_MAPPING.json --private-output "$GB_PRIVATE/ids.json"
```

Xác minh 36+6 ID khác nhau, số app và package bằng CheckSandbox.py. Kiểm tra SHA-1 theo APK do Play phân phối. Khi cần tạo lại tệp nhập, chạy `python3 -B Tools/PlayIntegration/PlayMetadata.py --import-zip Builds/PGS_ACHIEVEMENTS_IMPORT.zip` với đường dẫn chưa tồn tại. Hai CSV trong gói không có tiêu đề hoặc thư mục con.

Chỉ trên host tích hợp đã tách riêng, dùng plugin Google Play Games 2.3.0 → Window → Google Play Games → Setup → Android setup. Dán tài nguyên Android, bấm Setup. Giữ dữ liệu sinh ra ngoài Git. Không dùng overlay Guest vốn loại bỏ Games auto-init. Phải kiểm tra app ID, provider và client phù hợp trong manifest cuối. Sau khi trang chọn hồ sơ gắn đúng người chơi, nối hai mảng đã kiểm tra vào ConfigurePlay. Agent cần kiểm tra SDK Authenticate tự động, ManuallyAuthenticate từ nút, hồ sơ sau resume, đồng bộ các cờ thành tích và điểm cao nhất còn chờ từ hồ sơ bền vững. Đổi tài khoản phải hủy lượt gửi cũ. Không chuyển tài sản Guest mặc định.

Bản hiện tại chỉ có đường Guest và mô phỏng cục bộ. Lớp gửi chặn hồ sơ sai chủ, giao dịch cần xem xét hoặc revision đổi khi đang gửi. Cloud Read/Write trả Offline. Trước khi bật Saved Games phải có chọn hồ sơ, thông báo xung đột, xác nhận dữ liệu nguồn, kiểm tra ghi theo phiên bản và thử khôi phục. Không cộng ví hoặc trao lại vật phẩm đã tiêu thụ.

## Xác minh sandbox

Cài từ liên kết Internal testing bằng tester A. Kiểm tra ngoại tuyến, mở lại, từ chối đăng nhập rồi đăng nhập thủ công, giành thành tích đầu, gửi điểm, ngắt mạng và khôi phục. Xác nhận trên Play không trùng thành tích, điểm thấp hơn không hạ kỷ lục. Chuyển sang B lúc callback còn chờ rồi trở lại A. Hồ sơ, hàng đợi và số dư không được trộn. Kiểm tra tiếp trên máy thứ hai trước khi bật cloud. Nếu lỗi đăng nhập, đối chiếu dự án, package, SHA-1 bản cài thực tế, liên kết credential và danh sách tester. Chỉ xác nhận LIVE_SANDBOX_PASS khi có biên bản thật.

Nguồn Google về [cấu hình và tester](https://developer.android.com/games/pgs/console/setup), [Unity](https://developer.android.com/games/pgs/unity/unity-start), [định dạng nhập](https://developer.android.com/games/pgs/integrate-achievements), [mã vi](https://support.google.com/googleplay/android-developer/answer/7531318?hl=en) và [bảng xếp hạng](https://developer.android.com/games/pgs/leaderboards).
