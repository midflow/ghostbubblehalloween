# GBA-06C → D2

Giữ bảng 72 ID trong WORKLIST.csv. Chỉ 64 ảnh xem trước có tệp kiểm tra. Cả bốn thế giới còn thiếu stage 1080×2400 và plate 256×128 độc lập trong bộ preview. Không dùng storyboard hay ảnh toàn cảnh làm sprite. Cần bản duyệt của toàn bộ 72 mục, bao gồm bộ Boo nếu dùng lại.

|Nhóm|Dữ liệu cần có khi giao|
|---|---|
|Bóng|Alpha thân, tâm logic, kiểm tra nhận diện 32/48 px, biến thể có ký hiệu. Màu là thuộc tính gameplay.|
|Hũ|Front và back cùng canvas. Ghi chiều rộng hữu dụng của miệng, tâm miệng, điểm che khuất hoàn toàn, điểm sáng, mặt phẳng đáy, bề dày bệ và shadow. Tách riêng plate, không vẽ điểm.|
|Shooter|Điểm nòng trên canvas chưa trim và trục xoay. Gửi riêng ảnh hộp giữ bóng kế tiếp và Swap nếu khác mẫu.|
|Stage|Chỉ ra vùng lặp hoặc mở rộng, đường chân đất khi có gesture bar, vùng cần giữ trên tablet. Xác định rail đã ghép trong ảnh hay dùng slot riêng để không vẽ hai lần.|
|Vật cản|Bộ gốc chỉ có một ảnh obstacle dùng thử cho Stone. Cần lớp phân biệt Wax, Frozen, Web, Lock, Curse, Mystery, Shield, Portal, Barrier cùng ký hiệu trạng thái.|
|Phản hồi|Texture, điểm phát, màu, thời lượng, âm thanh và haptic tùy chọn. Giữ nguyên thời điểm logic. Kiểm tra 5 nhãn cộng điểm đồng thời ở 720 px.|

D2 cần duyệt khớp viền miệng theo từng bộ, kiểm tra chồng lấn bằng ảnh trên máy thật, màu khi bật trợ năng, HUD EN/VI, aspect đặc biệt, vòng đời cache và RAM trước khi mở theme hoàn chỉnh. Không bật Christmas từ lịch hay bằng giao dịch.
