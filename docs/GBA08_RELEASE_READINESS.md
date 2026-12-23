# Ghost Bubble Adventure · GBA-08

**COMPLETE_WITH_BLOCKERS · Ứng viên cục bộ, chưa đủ bằng chứng phát hành.**

## Phạm vi

GitHub PR #3, nhánh codex/gba-04-visual-integration, đích codex/gba-art-01. Tại thời điểm kiểm tra ban đầu GitHub báo mergeable=true, clean. main là tổ tiên của HEAD và git merge-tree dựng được cây không xung đột. Không tái hiện được mergeable=false nên không quy nguyên nhân cho một xung đột cụ thể. Không rebase, merge, đổi đích hoặc đổi bảo vệ nhánh.

Từ Production 11 (813f8cd) đến f9a2a74 có 38 commit, gồm cả bản vá Guest nằm ngoài Assets. Các thay đổi đã nghiệm thu được đưa vào C# dùng chung. Hai bản dựng dùng cùng cơ chế chọn theme, logic, hồ sơ, 150 tệp XML và các SDK nguồn. APK QA dùng package phụ, quảng cáo mẫu, không gắn mã Games và có fixture riêng. AAB dùng cấu hình thương mại, không cài để chạy QA. Mã 12 dựa trên App Bundle Explorer có mã cao nhất là 11 khi kiểm tra. Production 11 và Play Console không bị thay đổi.

## Bằng chứng PASS

- Bộ nhập xác minh 253 thành viên riêng gồm 81 sprite nền tảng, 5 bóng GBA-07A, 5 lớp ký hiệu, 6 phép GBA-07B, 29 sprite Christmas cùng metadata và dấu hoàn thành. Bản dựng xác nhận 45 sprite thay thế. Theme thử nghiệm không xuất hiện trong danh sách. Không xóa khóa dữ liệu hay tự sửa số dư.
- Kiểm kê 738 GUID nguồn và đối chiếu package lock. Validate-Campaign.ps1 kiểm tra 99 màn gốc. Cả 150 màn khớp digest bản đã nghiệm thu. Solver kiểm toán 284/297 ca gốc và 153/153 ca mở rộng. Mọi trace đã tạo được phát lại. 13 lần tìm chưa ra lời giải không chứng minh màn bất khả thi. Không thay đổi ngân sách, độ khó hay thưởng.
- Unity Edit và Play Mode trên host Android. Đã kiểm tra menu, bản đồ 99 điểm cũ và lưới 150 màn, Vertical, Rounded, safe area, lưu, phục hồi, áp lực, Flame, vật cản, 6 phép và 21 cặp. Các phép dùng kho có kiểm soát. Không tính các lần thắng fixture là nghiệm thu độ khó.
- Android API 35, trang 16 KB. Kiểm tra 12 cấu hình Original và Christmas, EN và VI, 720×1280, 720×1600, 960×1280. Giữ tọa độ ô, tường, vùng an toàn, điểm cấp đạn, nút đổi, nhãn, chỉ số và vùng chấm điểm của hũ. Điểm chìm và hình súng phụ thuộc artwork. Hai video hũ gồm 22 lần rơi mỗi theme qua 5 vị trí ở hai tốc độ. Fixture hình ảnh không cộng điểm gameplay. Replay thật màn 7 cùng seed 1729 qua bốn lần bắn khớp cả ô, trạng thái bàn, điểm vào hũ và 7.270 điểm cuối. Kiểm tra thêm cú đầu các màn 99, 100, 120, 149, 150 trên cả hai theme.
- 21/21 combo Christmas có va chạm, thay đổi bàn, trừ một lượt, tiêu hao phép và kết thúc hiệu ứng. Đã vào Rescue, Precision, Boss, Wave, Time, Clear và Survival qua đường tắt QA. Có bằng chứng Pause, Resume và bắn. Rescue cạn Flame sau 7 cú bắn. Survival từ 42 lên 152 bóng và thua do vượt vạch ở đợt 6. Time Attack hết giờ tự nhiên.
- Màn 7 thắng 21.900 điểm và 3 sao, nhận 30 xu, mở màn 8 sau khởi động lại. Đua giờ tiêu 30 xu cộng 10 giây, đánh dấu có trợ giúp, không Continue lần hai. Số dư 0 vẫn đúng sau mở lại. Đã xác nhận lưu các tùy chọn và Save & Home sau cú bắn 6.700 điểm, 24 lượt còn lại.
- Đổi ngôn ngữ trước bản đồ lần đầu vẫn có 5/5. Dùng hết 5 mạng, đổi ngôn ngữ và mở lại vẫn 0/5. Hồi tự nhiên đúng 1 mạng sau 900 giây, không lặp sau mở lại. Mã Profile và ProfileStore khớp commit R11. Hồ sơ giả schema 2 được nạp hai lần, giữ 0 mạng chưa rõ nguồn, tạo hạn mới, giữ 307 xu, 2 vé, 13 ngọc, booster, sao, điểm và mở khóa Mode.
- 52 kiểm tra công cụ Play và 3 nhóm kiểm tra nhận diện bản dựng. IntegrationChecks mô phỏng chuyển tài khoản, ví, giá, hủy, chờ, xác nhận sau ghi, callback trùng, mất kết nối, hoàn tiền, báo cáo thành tích. Đây là bằng chứng offline.

## Lỗi đã ghi nhận

Lần biên dịch đầu không truy cập được VillageArt.Validate từ assembly Editor, đã sửa và chạy lại thành công. AAB đầu bị bài kiểm tra IL2CPP loại vì còn MemoryPlatform. Bản thử lỗi không nằm trong gói. Bài đo Samsung đầu bị ngắt khi không còn đúng cửa sổ QA tại vòng 12. Giữ riêng số liệu, không cộng dồn. Xem evidence/exit-codes.json, audit và các báo cáo PSS.

## Chưa xác minh

NOT_RUN cho cập nhật Play-signed tại chỗ từ 11, phiên Google Play Games thật, tài khoản thứ hai, đồng bộ Saved Games, nạp giá và giao dịch sandbox trên chính mã 12, callback cấp thưởng từ quảng cáo thành công và đối soát refund trực tuyến. Không có giao dịch hoặc yêu cầu quảng cáo thật. Hồ sơ cục bộ không bảo đảm phục hồi vật phẩm tiêu hao đã dùng khi xóa dữ liệu. Chữ ký biên nhận, SKU, tài khoản, token và sổ giao dịch được kiểm tra phía client. Chưa có dịch vụ tin cậy độc lập để theo dõi refund hoặc thu hồi toàn cầu. Không tuyên bố đồng bộ cloud hay chống gian lận hoàn chỉnh.

Chưa chứng minh chơi thắng thủ công toàn bộ chiến dịch, mọi seed và mọi màn của từng Mode. Đã kiểm tra trạng thái Music, Sound, Haptic, Reduced Motion và ngôn ngữ sau mở lại. Cường độ rung và chất lượng âm thanh thực tế chưa được đánh giá cảm quan. Không suy rộng hiệu năng Guest cho bản thương mại có đăng nhập, checkout và tải quảng cáo đồng thời.

## Bản dựng và hiệu năng

- APK QA 38496102d1db6cd97a63e3ed0344f7c29ea863a9 · com.midflow.ghostbubble.qa · 52.415.199 byte. SHA-256 e8a5d222f8a282f076fa3e6d92da2bb723a194ee8e3d7634bbb8b142a303c9f2. Khớp SHA của tệp đã cài trên Samsung.
- AAB dde26bb3b8834f15b50cfdc345b41fbf0400ee39 · com.midflow.ghostbubble · 2.0.0 (12) · 55.002.515 byte. SHA-256 2f47d304c062f70a3ff0d5af1ad2c3dd7f11ba990868a6d2f47cefd5a6d8d441. Thay đổi duy nhất trong Assets từ APK là điều kiện biên dịch loại lớp mô phỏng khỏi biến thể thương mại. Kiểm tra payload trước và sau ký đạt. Chứng thư upload khớp, 3 build ID khớp symbols. Bundletool, manifest, Billing, AD_ID, Android API 36, ARM64 IL2CPP GLES3 và 16 KB đạt. Lớp cầu nối Java lịch sử mang tên GuestAds dùng chung. Mã quảng cáo thật chỉ trong AAB, không chạy trong phiên. Games v2 22.1.0, Unity IAP 5.6.2, Billing 9.0.0, Ads 25.6.0, UMP 4.0.0. Không thay đổi cấu hình phát hành.
- Samsung SM-G998B, Christmas, Rescue 4, 1080×2400 theo cấu hình có sẵn. Chạy 1.202,81 giây và 50 Restart liên tiếp, cùng PID và grid, các lượt reset về 15 cú, điểm 0. PSS trung vị 234,76 MiB, đỉnh 248,33 MiB qua 100 mẫu. Đạt mục tiêu 300 MiB trong bài này. 57.516 khoảng khung hình lấy mẫu trong 958,37 giây, trung bình 60,01 FPS, P95 16,80 ms, 6 khoảng trên 50 ms. Đỉnh 19,20 ms trong các cửa sổ lấy mẫu ±650 ms quanh dấu mốc Restart. Không khẳng định không giật ở mọi khung hình.
- Trên AVD 16 KB riêng, 4 lần đổi theme trở về 14 material, 40 texture Original hoặc 41 texture Christmas, 8 nút. Đỉnh PSS trong 24 mẫu chuyển theme là 179,04 MiB. Trước khi bật quảng cáo mẫu, sau bật, sau yêu cầu banner và đóng lần lượt 177,94 / 179,00 / 179,11 / 179,24 MiB. Máy ảo ngoại tuyến, không có lượt hiển thị thật. NOT_RUN cho peak khi tải quảng cáo thành công. Không dùng số AVD thay cho Samsung.

Xem OWNER_ACTIONS.md cho các điều kiện phụ thuộc Play. Các báo cáo, mapping, symbols, artwork và mã băm chỉ dành cho bàn giao riêng. Mở OWNER_REVIEW.html ngoại tuyến sau khi giải nén.

## Bàn giao riêng

Các đường dẫn OWNER_ACTIONS.md và evidence nằm trong ZIP riêng. Không lưu cấu hình tài khoản hoặc binary phát hành trên GitHub.

- GhostBubbleAdventure_GBA08_RC_dde26bb3.zip, 252.961.007 byte, 420 thành viên. Đã kiểm tra CRC, SHA-256, kích thước, thử giải nén và liên kết HTML. SHA-256 `9dd0607d40cea6485eda2bfb3fd8e6d01268047c51903cce29fb7cff92bb2f11`.
- Ban đầu trống khoảng 187 GiB. Dọn theo danh sách riêng của phiên, chạy thử trước rồi đối chiếu lại checksum sau khi dọn. Loại 13.187.820.840 byte theo kích thước tệp, dung lượng trống thực tăng 11.002.122.240 byte từ 188.210.753.536 lên 199.212.875.776 byte. Giữ dữ liệu R11, ZIP cũ, bản gốc mỹ thuật, log cốt lõi và cache chung. Không dùng runner GitHub.
