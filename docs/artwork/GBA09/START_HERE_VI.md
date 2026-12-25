# Xuân Phú Quý · Giao việc cho Design Agent

Bộ Tết Việt Nam đầu tiên của Ghost Bubble Adventure dành cho người chơi quốc tế. Boo mặc áo dài, đội khăn đóng, đi tìm 12 báu vật để thắp sáng phố hội. Mỗi thế giới mở miễn phí trong mùa. Người mua giữ giao diện và chương chơi quanh năm. Artwork cần có giá trị sưu tầm khi đã qua Tết. Đừng gắn năm, giá, huy hiệu sở hữu hay hạn dùng lên tranh.

## Cách dùng bộ bàn giao riêng

Mở index.html ngay trong thư mục Design sau khi giải nén. Xem bố cục Original, nét nổi và ánh sáng của nút, bóng, súng, Boo, hũ. So sánh với 49 tệp ở refs/tet. Đây là mẫu GBA-06D2 đã chạy được trong Guest, cần duyệt lại trước phát hành. Tài liệu này không cấp quyền thương mại hoặc công bố lại hình. Không đưa hình, PSD hay tài khoản lên GitHub công khai.

PRODUCTION.csv dùng để phân việc. TET_CONTRACT.json là nguồn đối chiếu từng tệp. 49 dòng GBA06D2 lấy trực tiếp từ manifest đã kiểm tra SHA, 45 dòng proposal là đề xuất cho phần mới. Giữ năm mặt nạ assist. Mỗi dòng review cần trả ảnh đã chỉnh hoặc xác nhận bằng cách trả lại chính ảnh đã duyệt kèm nguồn và quyền sử dụng. Không gộp ảnh thành nguyên màn hình.

## Phong cách và hai đợt trả hình

A · Duyệt trước một khung gameplay có HUD, năm hũ, bản đồ màu và trang chủ. Sau đó trả 52 PNG riêng gồm 44 ảnh review và 8 ảnh mới (gồm khung sự kiện và thẻ nhiệm vụ). Giữ ánh sáng góc trên trái, vật liệu ngọc trong, viền sáng, bóng tiếp xúc mềm và độ nổi như Original. Đỏ son và vàng kim cho chi tiết, xanh ngọc cho vùng nghỉ mắt. Tránh nền đỏ bão hòa ngay sau lưới. Logo wordmark chỉ chứa tên thương hiệu cố định, ưu tiên biểu trưng tách chữ. invitation và world_card để trống vùng tiêu đề, đồng hồ, giá, nút. Không vẽ sẵn chữ động, sao, máu, tiến độ hoặc điểm. Thể hiện rõ hai trạng thái sở hữu bằng huy hiệu vĩnh viễn và đồng hồ mùa.

B · Trả 37 PNG mới. Ba nền bản đồ, nút màn và khóa, 12 tư thế Boss, 12 báu vật, bốn tư thế Boo và bốn lớp hiệu ứng. Bản đồ chừa lối giữa cho sáu điểm bấm, tên và đường nối do game dựng. Giữ một tỷ lệ đầu, màu mắt và hướng sáng cho mọi tư thế. Mỗi Boss có chờ, trúng đòn, nổi giận và thất bại, cùng chân đế và pivot. Cánh hoa, pháo hoa, đốm sáng và bao lì xì là lớp rời, dùng được khi giảm chuyển động.

| Màn | Thế giới | Boss | Báu vật theo thứ tự ID |
|---|---|---|---|
| 1–6 | Chợ hoa ban mai, mái ngói, mai đào | Thần giữ vườn | 01 cành mai, 02 cành đào, 03 chậu quất, 04 bánh chưng |
| 7–12 | Phố đèn lồng, sông và hoa đăng | Linh vật canh cổng | 05 đèn lồng, 06 hoa đăng, 07 bao lì xì, 08 đồng xu |
| 13–18 | Sân đình đêm giao thừa, pháo hoa | Thần Dê Kim Ngọc | 09 ngọc bích, 10 trống hội, 11 pháo hoa, 12 dê vàng |

## Khớp với gameplay

- PNG sRGB, alpha thẳng, không halo hoặc nền caro. Nền kín có thể dùng RGB. Pivot chuẩn hóa từ trái dưới, border theo pixel trái, dưới, phải, trên. PPU là số pixel trên đơn vị Unity. Không cắt phần trong suốt. TMP EN/VI của game giữ toàn bộ chữ động.
- Năm bóng thường 416 × 416, 560 PPU. Hộp alpha ≥128 rộng và cao 367–370 px. Phân biệt màu lẫn biểu tượng. Giữ tâm tuyệt đối để lớp hỗ trợ khớp. Sáu phép vẫn lần lượt là nổ, quét trục, sét, cầu vồng, xuyên và lửa. Không thay đổi chức năng hoặc vùng va chạm.
- Nền stage thực tế 1080 × 1440, dù tên nguồn cũ có 20x9. Tách ground, rail, HUD. Giữ vùng bắn yên tĩnh. Soát 720×1280, 720×1600 và 960×1280, không kéo giãn tranh. Lề cắt không chứa nhân vật hoặc thông tin thiết yếu.
- Cùng một cặp cup.back và cup.front được dùng ở cả năm làn, bitmap 512² căn trùng. Từ trái trên, miệng là ellipse tâm (256,94), bán trục (125,35), bóng khuất hoàn toàn tại y=282. Lòng hũ rỗng, mặt trước che bóng từ vành trước. Bệ điểm, ánh sáng, bóng đổ tách riêng. Tâm ngang tại [92,224,360,496,628]/720 của dải giữa an toàn. Vị trí dọc tính theo biên súng, Swap và booster. Không vẽ năm hũ lên nền. CUP_ANCHORS.json là số đo **Original** để so sánh bố cục, không chép miệng hũ Original sang Tết.
- Không thay đổi lưới, súng, điểm xuất phát, đường ngắm, hình học logic hay phần thưởng. Trả kèm ảnh xem thử riêng để Owner đánh giá, không đặt trong runtime.

## Quy cách trả

Mỗi đợt là một thư mục A hoặc B. Tại gốc đặt file <slot>.png giữ dấu chấm trong ID, kèm delivery.json UTF-8. Có thể trả chung AB. Loại năm dòng retain. Dùng công cụ tạo SHA-256 thật cho từng ảnh. Ví dụ rút gọn dưới đây chỉ minh họa một mục.

```json
{"chapter":"tet_2027","version":1,"batch":"A","assets":{"normal.red":{"sha256":"…","source":"…","license":"…","bakedText":false}}}
```

Ghi rõ tác giả hoặc nguồn, quyền thương mại, hạn chế công bố, bằng chứng cho từng mục. Nếu quyền chưa rõ, ghi pending và giữ riêng. Gửi riêng phần source nhiều lớp để chỉnh sửa. Engineering kiểm tra với python3 -B Tools/GBA09/tet_art.py verify THƯ_MỤC. Đạt cấu trúc không thay thế duyệt hình và license.
