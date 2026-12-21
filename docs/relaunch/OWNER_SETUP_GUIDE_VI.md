# Checklist duy nhất · Ghost Bubble Adventure

**Đã tạo ứng dụng, khóa tải lên và ký bản 2.0.0 (1).** Bỏ qua bước tạo và ký lại. Kiểm tra bản sao lưu riêng. Owner tải build/GhostBubble-Upload-Signed.aab lên Thử nghiệm nội bộ. Chỉ dùng chứng chỉ app signing của Play để thiết lập OAuth bản phân phối.

Quyết định đã chốt cho ứng dụng mới **com.midflow.ghostbubble**. Tên hiển thị có thể đổi. Không sửa app cũ. Đã chấp nhận artwork AI. Dùng biểu mẫu OWNER_CONFIG_INPUT_TEMPLATE.json ngoài Git, giữ null ở phần chưa có. Đánh dấu true khi đã xác minh, false khi chưa bật. Dùng đường dẫn cục bộ cho bản xuất XML và sản phẩm. Chỉ điền ID cấu hình, URL, email hỗ trợ công khai và trạng thái. Không gửi JKS, mật khẩu, email tester, OAuth secret, token, thông tin mua hàng hoặc khóa dịch vụ. Mỗi phần bên dưới dẫn đến bảng nhập và cách xử lý lỗi trong cùng bộ tài liệu.

## 1 · Tạo app, ký và cài từ Play

- [ ] [Play Console](https://play.google.com/console/) → **Create app** theo [hướng dẫn từng bước](GOOGLE_PLAY_SETUP_STEP_BY_STEP.md). English (United States), Game, Free. Điền console.appCreated và highestUploadedCode, dùng 0 nếu chưa tải bản nào.
- [ ] [Tạo và sao lưu khóa](SIGNING_GUIDE.md). Đánh dấu uploadCertificateReady sau khi kiểm tra bản sao. Ký AAB tại máy. Nếu tên khóa đã có, không tạo đè. Không gửi khóa cho AI.
- [ ] **Internal testing** → **Create new release**. Chỉ tải AAB ký upload. Chọn khóa ký ứng dụng do Google quản lý. Đối chiếu 2.0.0 (1), tài khoản thử nghiệm và đường dẫn tham gia. Điền internalTrackState và optInUrl. Cài bằng Play, kiểm tra vào menu được khi offline.
- [ ] **App integrity** → **App signing key certificate**. Lưu cả hai SHA của Google Play. Chép thông báo điều kiện Production access từ Dashboard. Không gửi đơn phát hành.

## 2 · Games

- [ ] [PGS_SETUP_GUIDE.md](PGS_SETUP_GUIDE.md) → **Play Games Services**. Liên kết Android OAuth bằng package mới và SHA-1 app signing. Nhập PGS_ACHIEVEMENTS_IMPORT.zip, so 36 dòng với PGS_ACHIEVEMENTS.csv, tạo 6 bảng từ PGS_LEADERBOARDS.csv. Dùng hai tester riêng.
- [ ] Chọn **Get resources**, lưu XML Android ở thư mục riêng. Điền games.projectNumber dạng chuỗi, androidResourcesXmlLocalPath và ba trạng thái. Agent so XML với PGS_RESOURCE_MAPPING.json, đối chiếu chữ ký rồi thử đăng nhập và đổi tài khoản. Nếu tên tài nguyên khác, giữ nguyên XML để Agent sửa ánh xạ. Không chế ID hoặc bật ghi cloud khi chưa kiểm thử xung đột.

## 3 · Sản phẩm dùng một lần

- [ ] [IAP_SETUP_GUIDE.md](IAP_SETUP_GUIDE.md) → **Monetize with Play → One-time products**. Dùng đúng bốn ID theo IAP_PRODUCT_CATALOG.csv. Kiểm tra Buy option tương thích, quốc gia, currency và License testing. Ghi mã nước hai ký tự, giá bản địa hóa đang hoạt động vào từng ID và trạng thái tester. Tệp danh sách sản phẩm chỉ điền nếu đã có bản xuất lọc sạch.
- [ ] Chuyển kỹ sư kiểm tra [ma trận giao dịch](IAP_TEST_MATRIX.md). Giá không về thì kiểm tra nguồn cài, tài khoản, khu vực và tùy chọn trước. Chưa có trình xác minh đáng tin cậy nên không bật thanh toán thật.

## 4 · Quảng cáo

- [ ] [ADMOB_SETUP_GUIDE.md](ADMOB_SETUP_GUIDE.md) → [AdMob](https://apps.admob.com/) → **Apps → Add app**. Tạo riêng Android unpublished. Điền App ID mới, hai ad unit ID, trạng thái UMP và thiết bị thử. Không dùng ID cũ. Khi QA chỉ dùng quảng cáo mẫu. Giữ banner tắt. Kiểm tra quyền riêng tư và hủy video không cấp thưởng.

## 5 · Máy thật và hồ sơ phát hành

- [ ] Chỉ bật xiaomiSessionAuthorized khi đã dành riêng thiết bị, báo khung giờ rõ ràng. Chạy một phiên native GLES3 20 phút, ít nhất 50 Restart, FPS ≥59, median PSS <250 MiB. Kiểm tra không crash, ANR, OOM, sai replay, mất save hoặc trùng thưởng. Đo riêng 10 lượt video mẫu, gồm end card và 60 giây sau đóng. Không ghép phiên.
- [ ] **Store presence → Main store listing** và **Policy → App content**. Dùng bộ store, rà Data safety và quyền riêng tư. Điền tên nhà phát triển, email hỗ trợ, URL công khai thực sự truy cập được và nhóm tuổi dự kiến. Mở URL bằng phiên đăng xuất để kiểm tra. Không gửi nội dung nháp có trường thiếu. Hoàn tất kiểm tra giấy phép bên thứ ba, chi tiết bản ký cuối, thiết bị 16 KB, pre-launch và quyền sản xuất trước khi quyết định phát hành.
