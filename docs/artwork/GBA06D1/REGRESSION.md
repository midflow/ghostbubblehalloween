# GBA-06D1 · PARTIAL

Bản Guest bf161a05, Unity 6000.3.28f1, QA 12, ARM64 IL2CPP GLES3.
Không phát hành. Không dùng bản Play, dịch vụ thật hay đổi cấu hình thương mại.

## Kết quả theo nhóm

A · PARTIAL · Một registry và profile theo gói, alias tet_viet, giữ mặc định Original. Christmas chỉ ở QA. Chưa có cấu hình phát hành cho mùa mới.
B · PARTIAL · Năm màu riêng cho bốn bộ preview. ColorBallScript lấy ảnh theo BallColor. Chưa đo mọi trường hợp pool, tutorial, Objective, Continue và phục hồi trên Android.
C · PARTIAL · Đủ 24 ảnh special, 4 mẫu Stone. Sáu đơn và 21 cặp qua Unity bằng kho phép kiểm soát. Các loại cover khác vẫn dùng giao diện có sẵn, chưa duyệt ảnh từng tương tác.
D · PARTIAL · Năm hũ theo đúng lane, render tách lớp và nhãn thật. Đo 30 khung preview trên sáu kích thước, cộng năm hũ Original ở 720×1280. Chỉ một số tổ hợp tỷ lệ/theme được chụp. Đế, mặt đất, plate, bóng đổ và mép trước chưa có artwork cuối.
E · PARTIAL · Rơi vào miệng, che bởi mặt trước, pool theo lane, hủy theo thế hệ khi Retry. Fixture 1× và 0,25× có 154 callback trong 7 lượt chụp. Điểm fixture giữ 0. Không dùng fixture xác nhận ghi điểm. Chưa bao phủ mọi ngắt giữa chừng, đồng thời thắng/thua, che khuất từng frame.
F · PARTIAL · 50 lần đổi trên Home, mở lại sau khi lưu, kiểm tra ID và manifest. Chưa profile listener, thiếu RAM và ngắt giữa quá trình nạp.
G · PARTIAL · HUD và lời nhắc theo dữ liệu sẵn có, lớp preview có nhãn riêng. Chưa nghiệm thu toàn bộ EN/VI, palette, âm thanh, haptic và VFX từng mùa.
H · PARTIAL · Kiểm tra gói, chuẩn hóa tên, dry-run, stage, nhập chọn lọc, đối chiếu và rollback bằng fixture. Chưa có gói 06C để xác nhận hợp đồng thực, nhận diện chữ tự động chỉ ở mức dấu hiệu.
I · PARTIAL · Sửa tràn vùng súng bằng khoảng trống đo từ runtime. Còn thiếu ma trận 9:18, 9:19.5, notch lệch, gesture và mọi cặp theme/tỷ lệ.
J · PARTIAL · So sánh replay và kiểm thử Unity theo danh sách bên dưới. Chưa chứng nhận đầy đủ từng mode và mọi thao tác lưu/tiếp tục.
K · PARTIAL · Có PSS Home trên AVD. Chưa đo gameplay trên Xiaomi, texture residency từng nhóm và chi phí bộ nền mới.
L · PARTIAL · Android AVD 16 KiB. Xiaomi 14T NOT_RUN vì macOS không liệt kê USB và adb 37.0.1 không có transport vật lý. Không có kết quả 20 phút hoặc 50 Retry mới.
M · Theo biên nhận đóng gói và push trên Draft PR #3. Chỉ một APK. Dữ liệu riêng khôi phục bằng hai ZIP gốc Owner giữ.
N · PASS · Xem 08_CLEANUP. Không xóa dữ liệu điện thoại.

## Nguồn bằng chứng

• 636b8eb8 trước sửa bố cục. Android AVD màn 7, bốn lần vuốt giống nhau × 5 bộ × 3 seed. Đối chiếu ô gắn, hash bàn, màu hiện tại/kế, con trỏ RNG đạn, điểm, trạng thái và số dư xu. 1729 → 6700, 42 → 1445, 2026 → 210. Lần đầu dừng vì hết mạng sau năm lượt vào màn. Dùng hồ sơ tạm mới trên AVD giữa các nhóm. Không tăng lượt hoặc sửa economy.
• bf161a05 sau sửa. Replay lại seed 1729 trên cả năm bộ và đo lại 7 trường hợp hũ. Hình học, collider, neo súng, vùng Swap và booster được đối chiếu với bản trước. Điểm thực đã có trước khi các callback cộng dồn nhãn +1025. Đây là lượt chơi dở, không phải bằng chứng cấp thưởng chiến thắng.
• Unity trên host Guest. CoreChecks, IntegrationChecks và cast matrix trước sửa. 99 XML giữ nguyên, kiểm tra cấu trúc 150 layout. Solver báo 284/297 trên tập gốc và 153/153 trên tập dự thảo. Không coi là tỷ lệ người chơi thắng. Ghi nhận 25 layout cũ có cụm mất liên kết theo báo cáo solver, giữ nguyên dữ liệu. Flame 27 màn × 3 seed, Pressure 40 layout, Wave, tiến trình, phục hồi, tách tài khoản, ví và giao dịch mô phỏng. Bộ host gồm 21 test và bộ PlayIntegration 52 test. Chỉ offline/mock. Chưa kiểm tra Play sandbox hoặc quảng cáo thật.
• Xiaomi GBA05 từng có 54 reset và PSS sau Retry trung vị 225,86 MiB, đỉnh 273,65 MiB. Đây là số liệu lịch sử. Không so trực tiếp với PSS Home trên AVD. Chưa xác nhận ngưỡng gameplay dưới 300 MiB, mục tiêu 250 MiB, FPS hoặc Retry dưới 50 ms của bản mới.

## Sẵn sàng

ENGINEERING_READY_FOR_ARTWORK = PARTIAL. Có thể tiếp nhận mẫu để kiểm tra, chưa tự động phát hành.
ARTWORK_INTEGRATION_PENDING = YES. GBA06C_Gemini_Input chỉ là tài liệu và sprite tạm. Không thay sản phẩm của Gemini.
DEVICE_QA_STATUS = NOT_RUN trên Xiaomi. Chỉ cần cáp dữ liệu và thiết bị khả dụng khi tổ chức đo.
RELEASE_CANDIDATE_STATUS = NOT_RC.

GBA-06D2 cần chốt miệng và trục súng theo từng bộ, nhập stage và plate đã duyệt, kiểm tra mọi cover, ký hiệu trợ năng, layering, cảnh báo, RAM và Retry trên máy thật. Không tự chuyển theme theo ngày.

## Đo trên AVD

50 thao tác chuyển host theme ở Home, 50 sự kiện apply, 14 material ở mỗi lần đo, 9 nút Original và 12 nút ở giao diện ART03. Khởi động lạnh trở lại Halloween. Không tính thao tác này là 50 Restart. 17 mẫu PSS gồm cả khởi động, trung vị 190,62 MiB, đỉnh 191,09 MiB, chênh mẫu đầu/cuối +84,19 MiB. Mẫu đầu khi đang khởi tạo là 106,87 MiB. Năm mẫu cuối dao động dưới 0,04 MiB. Native Heap cao nhất 29,61 MiB, Java 4,95 MiB, Private Other 75,69 MiB. Android báo Graphics 0 trên AVD nên không đủ cơ sở tính chi phí GPU. Không kết luận không rò rỉ.

Ở 720×1600, khung hũ chồng 47,07 px lên vùng súng trước khi sửa. Bản mới có 5,77 px trống phía trên và 2,57 px phía dưới. 1220×2712 trước sửa chồng 79,75 px và nay cách 9,77 px. Original giữ số đo ban đầu, không áp quy tắc hũ mới. Chính xác từng lane trong bảng bounds.csv.

## Replay Unity sau sửa bố cục

Host Guest cô lập, dữ liệu đầu vào cố định, không nạp lớp preview khi chạy cadence. Màn 41 và 32, seed 1729, 42, 2026 tại 30/60/120 FPS mô phỏng khớp 258 cú bắn, 18 lượt thắng, không đổi ngân sách. Thử nhịp biến thiên có 86 cú, 6 lượt thắng. Bộ kiểm tra từ chối các thay đổi sai lệch có chủ ý. Bảy replay seed 1729 thắng ở màn 33, 41, 32, 38, 48, 53, 37. Cả 13 lệnh Unity trả mã 0. Xem Tools/GBA06D1/cadence.sh và 04_GAMEPLAY_QA/Cadence trong ZIP. Chỉ kiểm tra tính nhất quán logic. Chưa đo FPS thực tế, frame time hoặc thời gian Restart trên điện thoại.

## Bàn giao kỹ thuật

Runtime bf161a05b30603a301980b7275fed2ea2379fab5. APK Guest com.midflow.ghostbubble.qa, 62 554 415 byte, SHA-256 0216c4e488d20abc1628c072426494754af9078d08b44e2c4e920e2d363684c7. Manifest, hợp đồng và yêu cầu sản xuất nằm trong docs/artwork/GBA06D1. Cần tâm logic, bề rộng miệng hũ, biên che khuất, trục súng, điểm neo và lớp trước/sau cùng kích thước. Các số đo preview trong CUP_ANCHORS_PROPOSED.json dùng gốc trên trái theo px.
