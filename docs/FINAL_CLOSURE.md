# GB-FINAL-CLOSURE · COMPLETE_WITH_ENGINEERING_BLOCKERS

Đã đóng phạm vi tính năng, mỹ thuật Premium Glossy Halloween và kiến trúc gameplay. Chưa đạt RC. Không có thay đổi runtime, XML, PlayerPrefs, package, chữ ký, cấu hình Production hoặc chất lượng hiển thị. Giữ nguyên APK Guest Development nội bộ 6e7182e, 54.820.974 byte. Không tạo bản Release thiếu art, AAB thay thế hay số đo điện thoại mới.

## Xiaomi 14T · bằng chứng F12 trước đợt này

DEVELOPMENT_MEMORY_OPTIMIZATION = STOPPED_WITH_EVIDENCE

MEMORY_ACCEPTANCE_250_MIB = FAILED

Rescue 17, 1729, 1220×2712, GLES3, không tải quảng cáo. Trung vị 328,85 MiB, 19/19 mẫu từ 328,06 đến 332,75. Cần giảm hơn 78,85 MiB để xuống dưới 250. Reserved 111,07 MiB, texture 22,81 MiB, allocated đổi 0,08 MiB. Bốn cửa sổ trọn vẹn, 241,50 giây, 14.536 khung hình, 60,19 FPS, P95 16,85 ms, tối đa 33,22 ms, 30 cú bắn. 12 vòng Restart trước khi gián đoạn. Ba tệp save giữ nguyên. Không ngoại suy 20 phút.

Direct backbuffer, IL2CPP, khối cấp phát native nhỏ hơn, vòng đời UI, R8 và DEX 19,29 xuống 8,38 MB đã được giữ. Cùng APK từng đạt 300,73 MiB khi swap lên 79,56 MiB. Độ biến động vượt mức cải thiện lặp lại. Hai phép đối chứng Release thiếu art 286,09 và 287,07 MiB cũng vượt ngưỡng. Chưa chứng minh 250 MiB khả thi trên bản đầy đủ. Máy ít RAM có rủi ro thu hồi tiến trình khi mở SDK. Chưa có cơ sở cấp ngoại lệ. Chỉ đo một lần có kiểm soát sau khi đủ điều kiện. Xem FINAL06_MEMORY.md.

## Độ tin cậy và hồi quy

Unity 6000.3.28f1, host tách biệt. Kết quả chi tiết trong ACCEPTANCE_MATRIX.md và evidence. Lần ProgramChecks -nographics đã in kết quả nhưng thoát 132. Crash report chỉ tới GC Mono khi lấy PackageInfo lúc thoát. Chạy lại cùng kiểm tra với đồ họa cho mã 0. Chưa xác định nguyên nhân sâu của lỗi Editor. Không bỏ qua mã 132. Precision ban đầu bị công cụ tạm so ID dạng chuỗi với số, đọc lại cùng trace bằng ID số và đối chiếu từng bước. Không đổi expected hoặc ngân sách. 60 wave là mẫu hữu hạn.

Python discovery truyền nhầm chữ discover vào ba chương trình nhận đường dẫn. Đã chạy riêng 21 test chính, 17 PlayIntegration, 10 MemoryLab và ba trình kiểm tra log có tham số. Đường dẫn contacts/final ban đầu thiếu, đã dùng contacts/regression/pinned.log. Bản ghi Android ngày 16 bị từ chối vì không có lượt thưởng Endless sau cú thứ ba. Bộ touch ngày 17 đúng luật, 26 cú và delta coin 65/0/0/0. Đây là kiểm tra lại dữ liệu lịch sử. Bộ mô phỏng cũ thiếu Java Heap và RSS, đã bổ sung trường dữ liệu giống F12. Công cụ mới xác nhận đủ dữ liệu nhưng trả lỗi nếu RAM hoặc FPS trượt.

## SDK và phát hành

PlayBridge chỉ cho đăng nhập khi có mapping. PlayServices ràng buộc tài khoản, chặn điểm có hỗ trợ và trả Offline khi đọc/ghi cloud. Không xác nhận chuyển hồ sơ hoặc khôi phục xuyên tài khoản. Bốn SKU chỉ hiển thị giá lấy từ cửa hàng. Kết nối trước đây không trả báo giá dùng được. Không giao dịch hay cấp hàng. Giới hạn units về miền int64 của Money. Ledger kiểm thử lưu trước xác nhận, deferred, cancel, lỗi đĩa, restart, trùng, hoàn tiền và chi phí ticket. Coin và vé hỗ trợ Continue qua luật hiện tại, thêm lượt, thời gian và hồi Flame theo chế độ. Không hứa phục hồi consumable đã dùng.

Giữ banner tắt, không đặt banner trong gameplay. Interstitial chỉ ở chuyển cảnh tự nhiên, tránh hướng dẫn, Pause, Boss và lúc chơi. Rewarded tự chọn, đóng đơn thuần không được cấp quyền. Cần kiểm thử lại UMP, privacy options, tải, hủy, callback trùng, lỗi show, destroy và chuyển nền trên candidate. Công cụ mới tách đỉnh lúc phát, end card và sau đóng đến giây 60, từ chối ghép phiên hoặc đổi PID. Chưa thử quảng cáo thật.

Xem ACTIVE_BLOCKERS.md, OWNER_ACTIONS.md và RELEASE_CHECKLIST.md. Đợt này không cho phép thao tác Xiaomi, upload, merge hoặc phát hành.
