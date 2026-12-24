# GBA-08 · Phục hồi bộ nhớ sau quảng cáo · 24/12/2026

**Chưa đạt RC**. Owner bỏ giới hạn đỉnh 350 MiB trong lúc xem quảng cáo. Giữ ngân sách PSS 300 MiB khi chơi bình thường. Đỉnh và các mẫu sau khi đóng vẫn được ghi lại. Không tự đặt trần thay thế.

## Bản thay đổi

- Khi hủy video trước khi SDK phản hồi, lượt tải từng bị giữ vô thời hạn. Bài kiểm tra JVM tái hiện lỗi trước sửa. Nhả lượt tải khi hủy và bỏ qua callback cũ để tránh ảnh hưởng yêu cầu mới.
- Khi nhận thông báo bộ nhớ thấp hoặc giao diện bị ẩn, bỏ banner, quảng cáo toàn màn hình đang chờ và lượt tải chưa hiển thị. Bảo toàn video đang phát và kết quả đã nhận. Không dựa vào việc mọi thiết bị đều gửi cảnh báo trước khi dừng tiến trình. [Android ComponentCallbacks2](https://developer.android.com/reference/android/content/ComponentCallbacks2#TRIM_MEMORY_UI_HIDDEN)
- Dọn listener, gỡ banner khỏi khung nhìn rồi gọi destroy. Tách các bước để một ngoại lệ không chặn phần còn lại. [AdMob Android](https://developers.google.com/admob/android/banner)
- Ở bản QA đầu, Android đã bỏ banner nhưng Unity vẫn chặn thao tác tải lại. Bản cuối kiểm tra trạng thái native trước khi yêu cầu và ngăn tác vụ chờ cũ can thiệp. Máy ảo nhận RUNNING_LOW, log ghi nhận banner released rồi requested và loaded lần nữa sau khi bấm. Đây là tín hiệu mô phỏng, chưa phải thử cạn RAM trên thiết bị thật.

## Kết quả

Unity 6000.3.28f1, ARM64 IL2CPP GLES3, Guest QA riêng com.midflow.ghostbubble.qa, versionCode 12. APK 52.424.455 byte. SHA-256 trên máy ảo trùng tệp build 1cf91c27427b10fd78e824a938695386f08f2dfae20d62643a4cd3c48a127c31.

Android API 35, máy ảo GBRecovery, 720×1280, chỉ dùng quảng cáo mẫu. PSS của riêng tiến trình game, đơn vị MiB. Mốc đầu là trung vị ba mẫu trước yêu cầu. Đỉnh là mẫu lớn nhất từ yêu cầu tới đóng. Mỗi giây lấy khoảng một mẫu nên có thể bỏ sót đỉnh ngắn. Trung vị cuối tính từ giây 50 tới mẫu đầu tiên đủ 60 giây sau đóng.

| Video mẫu | Trước | Đỉnh | Đóng | +5 s | +15 s | +30 s | +60 s | Trung vị cuối |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Lượt đầu sau banner | 202,93 | 229,83 | 220,95 | 219,49 | 215,07 | 214,75 | 214,67 | 214,72 |
| Lượt kế tiếp | 214,68 | 229,27 | 222,12 | 220,55 | 216,07 | 215,85 | 215,77 | 215,78 |

Hai lượt đầu nhận đúng một sự kiện thưởng mỗi lượt, màn thử hiển thị một vé xem trước, không lưu vào ví. Lượt đầu bắt đầu khi banner vẫn hiện. Lệnh UI_HIDDEN bị máy ảo từ chối, banner được gỡ khi yêu cầu video. Đã gửi RUNNING_CRITICAL sau khi nhận thưởng trước khi đóng lượt đầu, không có log xác nhận callback trong lúc quảng cáo hiển thị. Không tính đó là bằng chứng chịu tải thực.

## Chuỗi mười video sau hai lượt đầu

834 mẫu trong cùng tiến trình. Đủ mười chuỗi yêu cầu → tải → hiển thị → nhận thưởng → đóng. Ở cả mười lượt, ứng dụng trở lại màn hình thử và lưu được 60 giây quan sát. Không thấy sự kiện crash, ANR, tiến trình chết hoặc bị kill. Log Unity ghi đúng 12 kết quả xem trước với một vé cho tổng cộng 12 video. Sau khi tắt chế độ thử, Shop hiển thị 0 vé.

| Lượt | Mẫu | Trước | Đỉnh | +60 s | Trung vị cuối | Chênh với trước |
|---|---:|---:|---:|---:|---:|---:|
| 01 | 80 | 215,74 | 230,34 | 217,00 | 217,03 | 1,29 |
| 02 | 113 | 217,01 | 234,92 | 221,95 | 221,98 | 4,97 |
| 03 | 80 | 221,95 | 230,36 | 222,47 | 222,50 | 0,55 |
| 04 | 80 | 222,47 | 231,64 | 223,09 | 223,09 | 0,62 |
| 05 | 81 | 223,09 | 234,17 | 222,14 | 222,19 | -0,90 |
| 06 | 80 | 222,13 | 230,82 | 223,05 | 223,09 | 0,96 |
| 07 | 80 | 223,05 | 230,97 | 223,58 | 223,61 | 0,56 |
| 08 | 80 | 223,57 | 231,67 | 224,26 | 224,30 | 0,74 |
| 09 | 80 | 224,27 | 239,38 | 224,93 | 224,96 | 0,69 |
| 10 | 80 | 224,93 | 239,37 | 225,70 | 225,73 | 0,80 |

Trung vị cuối phiên tăng từ 222,50 MiB ở nhóm 2–4 lên 224,96 MiB ở nhóm 8–10. Chênh lệch 2,46 MiB. Java Heap tăng 3,62 MiB, Native Heap tăng 0,05 MiB, Code giảm 0,50 MiB. Các trung vị được tính riêng nên không cộng trực tiếp. Mười lượt đều giảm so với đỉnh. Mức cuối chưa về mức xuất phát. Chưa đủ bằng chứng kết luận rò rỉ. Nếu xu hướng tái diễn trên máy thật, cần kiểm tra đối tượng Java còn được giữ sau các lần thu gom bộ nhớ.

**Bằng chứng lỗi công cụ**. Trình điều khiển ban đầu ngừng bấm ở lượt 2 vì video có nút đóng ở vị trí khác, trả mã 1 sau khi bộ ghi độc lập kết thúc. Đã kiểm tra ảnh, đóng bằng tay sau thưởng rồi tiếp tục điều khiển lượt 3–10. Bộ ghi vẫn chạy xuyên suốt. Không ghép phiên. Kiểm tra độc lập ReviewAdSeries trả mã 0, xác nhận đủ mười hồ sơ, cùng phiên, đúng thứ tự, không mất mẫu vượt giới hạn. Giữ lỗi điều khiển trong warm.log và exit.json.

**Thao tác sau chuỗi**. Tải banner, về Home Android, nhận owner hidden và banner released, mở lại cùng tiến trình và tải lại thành công. Tắt mẫu, mở Pumpkin Village màn 1, bắn một quả. Lượt giảm từ 25 còn 24, điểm tăng từ 0 lên 450. PSS tức thời sau cú bắn 256,41 MiB. Một mẫu không xác nhận ngân sách chơi dài hạn.

## Giới hạn và kiểm tra lại

Mẫu Graphics đều trả về 0 trên máy ảo. Không dùng số đo này để ngoại suy bộ đệm GPU hoặc giới hạn RAM trên Samsung. Không có bằng chứng loại trừ rò rỉ trên thiết bị thật. Không so sánh trực tiếp với đỉnh 585,65 MiB của Samsung ở đợt trước. Không phát sinh giao dịch hay quảng cáo thật.

Đã chạy 93 kiểm thử host, gồm 64 PlayIntegration, 11 GBA08, 10 MemoryLab, 2 RewardProbe và 6 EnduranceController. Kiểm tra callback Android dùng SDK giả lập trên JVM. EnduranceController chạy mô phỏng. ZIP lưu cả lỗi trước khi sửa và kết quả chạy lại. Không chạy lại toàn bộ campaign, Play Billing hoặc nâng cấp bản phát hành.

Để đo lại trên thiết bị QA có quyền sử dụng riêng, mở Test ads trong Shop, chạy python3 -B Tools/PlayIntegration/AdRecovery.py OUT video --guest --ten rồi chủ động xem quảng cáo mẫu sau ít nhất ba mẫu nền mỗi lượt. Mỗi lượt đóng sau khi có thưởng và giữ màn hình trong ít nhất 60 giây. Dùng python3 -B Tools/PlayIntegration/ReviewAdSeries.py OUT/cycle-* --summary trend.json > warm.csv với thư mục đầu ra mới. Xem memory.csv, events.txt và health.json của từng lượt.

## Điều kiện còn lại

- **NOT_RUN** trên Samsung với APK mới. Máy đã chuyển khỏi Ghost Bubble QA. Cần một phiên riêng cho chuỗi mười lượt và kiểm tra trở lại gameplay, theo dõi đồ họa, ANR, crash và phục hồi khi bộ nhớ thấp.
- **BLOCKED** với các nhánh UMP bắt buộc đồng ý, từ chối và sửa lựa chọn. Cần môi trường phân phối biểu mẫu. Lần kiểm tra trước ghi nhận hai thông báo AdMob còn ở nháp. Không tự xuất bản.
- Đã loại việc đối soát đơn sandbox cũ khỏi phạm vi theo yêu cầu. Không điều chỉnh ví. Chưa có bằng chứng mới về xác minh giao dịch đáng tin cậy và thu hồi xuyên thiết bị.
- Giữ nguyên Production 11, Internal 14, khóa ký, Play Console, gameplay và dữ liệu người chơi. Không tạo AAB mới.
