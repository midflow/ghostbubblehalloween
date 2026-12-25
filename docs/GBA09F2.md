# Điện phong ấn • GBA-09F2

Bảy màn Tết dùng dây bóng treo trong phòng riêng. Số nhỏ trên bóng là tầng. Chỉ mắt cuối của dây đang sáng nhận sát thương, mỗi lượt phá tối đa một mắt cùng màu. Phải hoàn thành cả tầng trước khi mở tầng khác. Đá chắn đường bắn, người chơi có thể bật tường một lần. Đổi nghĩa là bắn viên kế, giữ viên hiện tại. Chọn rồi hủy trước khi bắn không tốn lần đổi. Đạn không đổi theo màu còn trên bàn. Bắn không trúng vẫn tốn lượt và phép đã nạp. Không tự kết thúc khi hết khả năng thắng.

Mỗi mắt cho 100 điểm khi hoàn tất. Tất cả màn này đòi hỏi một lượt cho mỗi mắt, do đó thắng được ba huy chương. Phần thưởng lần đầu và nhiệm vụ ngày vẫn do ChapterProgress xử lý. Đây là luật không trợ giúp. Không sử dụng kho đồ, quảng cáo hay Continue. Nếu cần chế độ trợ giúp sau này, đề xuất tách thành luyện tập, lưu kết quả riêng, chờ Owner chốt quyền lợi trước khi nối vào Shop. Không tiêu hao tài nguyên có sẵn.

- 5, 10, 15, 17 là Unique Puzzle. 6, 12, 18 là Unique Boss. 1, 2, 7 Easy. 3, 8, 13 Normal. 4, 9, 11, 14, 16 Hard. Đây là phân loại thiết kế. Độ khó cảm nhận còn cần người chơi đánh giá.
- Boss 6 có giáp và lõi. Boss 12 có giáp, ấn và lõi, cần bom. Boss 18 nổi giận lúc 8/16 HP, trượt mất thêm một lần đổi nếu còn. Lõi X cần kết hợp bom và tên lửa. Hai phép này dùng làm chìa khóa xuyên giáp riêng cho phòng ấn. Không áp dụng sát thương diện rộng của campaign.
- Màn ở bản đồ có chữ QA là đường vào tập thử riêng của Guest ngoài mùa, không cấp thưởng hoặc ghi đè tiến trình. Trong lượt bình thường, mỗi lần chọn hoặc bắn đều lưu vào hồ sơ của chủ hiện tại. Bắn ghi kết quả trước hoạt ảnh. Quay lại qua bản đồ để tiếp tục. Dữ liệu cũ thiếu trường mới vẫn dùng được. Không tái sử dụng lịch sử nếu đổi revision.
- TetSeals.txt có ưu tiên cao hơn dòng tương ứng trong Tet2027.txt. Dòng cũ giữ làm đối chứng lịch sử. ChallengeRun từ chối mở bảy màn bằng luật cũ. Màn thường và tất cả XML campaign giữ nguyên.

## Tác giả màn

Sửa Assets/SweetHalloween/Resources/TetSeals.txt. Mỗi dòng có chín trường cách nhau bởi dấu cách.

```
id stage revision UniqueBoss|UniquePuzzle ammo budget swaps rageAt chain1/chain2/chain3/chain4
```

Mã đạn 1 xanh dương, 2 xanh lá, 3 đỏ, 4 tím, 5 vàng. Chuỗi đạn dài budget + 1, gồm viên hiện tại, dự phòng và phần còn lại. Ghi mỗi dây từ dưới lên trên, 1–5 mắt. Mỗi mắt có ba ký tự là màu, tầng 1–3 theo thứ tự không giảm và rune. Dấu chấm là thường, + tặng bom, * tặng tên lửa, B cần bom, X cần cả hai. Ví dụ 21+32B cho bom từ mắt xanh lá tầng một, giáp đỏ tầng hai cần bom. Đặt rageAt bằng 0 để tắt cuồng nộ. Tăng revision khi đổi luật hoặc dữ liệu. Bản Tết giới hạn bốn dây, tối đa một bật tường, không sinh hàng, không timer.

Dùng Unity 6000.3.28f1, Mono trong Editor và Python 3.9 trở lên. Đặt UNITY_EDITOR như README. Chạy trong repo ở nhánh đang sửa.

```bash
bash Tools/GBA09/Seals/run.sh "$PWD/Builds/G09/design-A"
bin="$(dirname "$UNITY_EDITOR")/../Resources/Scripting/MonoBleedingEdge/bin"
"$bin/mono" Builds/G09/design-A/solver.exe new 18 16 3 5 2 4 18
# Sửa một dòng, tăng revision, chạy lại trong thư mục mới.
bash Tools/GBA09/Seals/run.sh "$PWD/Builds/G09/design-B"
diff -u Builds/G09/design-{A,B}/proof.csv
```

Tham số new là màn, số mắt, số tầng, số lần đổi, kiểu phép (0, 1, 2), số thời điểm có ít nhất hai đích phá được trong mô hình rộng, seed tạo màn. Trình tạo chỉ in ứng viên. Thẩm định bằng Unity sau khi sửa. Nếu thêm ID mới, cập nhật danh sách phân loại, định tuyến, bộ kiểm tra, bảng chương và giao diện. Bộ tạo này chưa hỗ trợ tự tạo vật lý tùy ý ngoài bốn dây.

## Cách đọc bằng chứng

Đọc proof.csv, contacts.csv và các tệp theo số màn. Trong 3S1, 3 là dây thứ ba từ trái, S đổi, F bắn thường, 1 là mặt nạ phép (0 không, 1 bom, 2 tên lửa, 3 cả hai). 0 ở đầu là trượt. Góc đo từ phương thẳng đứng, dương về phải. Kéo để xem đường chấm rồi thả. Mỗi tệp số.csv liệt kê tất cả thay đổi một thao tác ở tiền tố đúng và khả năng cứu ván. File controls so sánh chính sách. File pacing kiểm tra tích phân trình bày theo bước mô phỏng, không đo FPS thiết bị.

Mọi tiếp xúc Physics2D đều ánh xạ vào một trong bốn mắt dưới hoặc trượt. Các góc cho cùng hành động và trạng thái được gộp, kể cả hai phía bật tường. Bộ giải cho phép cả các đích bị che. Duyệt mọi đích đó, trượt, đổi hợp lệ và mọi tập phép từ nguồn đang có. Trạng thái chứa độ dài còn lại từng dây (suy ra mọi ô, giáp, pha, HP), vị trí trong hàng đạn bất biến, màu giữ, số lần đổi và phép. Mỗi lượt giảm ngân sách, không có chu trình. Loại nhánh khi mắt còn lại nhiều hơn lượt vì không cú nào phá được hai mắt. Bảng nhớ chỉ dùng trong một định nghĩa màn. Nhiều tiền tố cùng trạng thái vẫn được tính riêng. Dừng sau hai nghiệm phân biệt.

Không lấy mẫu góc để loại trừ đường thắng. Nếu mô hình rộng chỉ có một nghiệm thì mọi đường thắng thực đều phải trùng nghiệm đó. Cần thêm một nhân chứng thực bằng CircleCast của game cho từng cú. Các mục tiêu bị che hoàn toàn được xác định bằng khoảng góc tiếp tuyến của đĩa đã cộng bán kính đạn, khoảng cách trước sau và dư biên 1 độ. Mẫu cách 0,05 độ chỉ dùng chọn góc dễ thao tác và đo độ rộng gần đúng. Không ước lượng xác suất người chơi từ tần suất chiến thắng của máy.

- UNIQUE_PROVEN khi có cả cận trên đầy đủ và chuỗi thực thi được. Với bộ hiện tại, số mắt cũng là cận dưới số lượt.
- MULTIPLE_SOLUTIONS khi hai chuỗi có nhân chứng thực. Xem .paths và contacts.csv để phát hiện đường tắt.
- UNSOLVABLE khi ngay cả mô hình rộng cũng không có nghiệm.
- UNITY_PARITY_FAILED khi đường ứng viên không tái hiện hoặc không đạt biên thao tác. Điều này chưa chứng minh vô nghiệm.
- SEARCH_INCONCLUSIVE nếu chưa chạy hết, lỗi công cụ, chỉ có heuristic hoặc thiếu nhân chứng. Trình kiểm tra trả mã khác 0 khi thiếu bằng chứng. Không áp dụng chứng minh cho 11 màn thường, đồ trợ giúp hay một thay đổi vật lý sau này.

## Tái tạo đối chứng

Đặt biến REF đến thư mục evidence/reference trong gói QA. Các ván lịch sử gồm đầy đủ 18 màn trước khi đổi luật. OLD trỏ tới evidence/before.csv. Chạy trong Bash từ thư mục gốc, dùng thư mục mới cho mỗi thử nghiệm.

```bash
export OUT="$PWD/Builds/G09/new-study"
mkdir -p "$OUT"
bash Tools/GBA09/Seals/run.sh "$OUT/proof"
python3 -B Tools/GBA09/Seals/regular.py "$OUT/regular" "$REF"
python3 -B Tools/GBA09/Seals/classic_controls.py "$OUT/control" random largest score noSwap noSpecial immediate wrongOrder
python3 -B Tools/GBA09/Seals/summary.py "$OUT/report" "$OUT/proof" "$OLD" "$OUT/regular/regular.csv" "$OUT"/control/*/outcomes.csv
python3 -B Tools/GBA09/check_offer.py
```

Xem [trước và sau](evidence/GBA09F2_COMPARISON.csv), [các chiến thuật](evidence/GBA09F2_SIMULATION.csv) và [phạm vi duy nhất](evidence/GBA09F2_PROOF.csv). Phần cũ dùng UnityWinSearch lấy mẫu các góc nguyên trong khoảng ±60 độ, không tìm kiếm đầy đủ. Bộ so sánh tối đa hóa kích thước nhóm hoặc điểm trực tiếp cộng điểm rơi ước tính. Đối chứng sai thứ tự ưu tiên nhóm nhỏ và ít mục tiêu. Trong phòng ấn, mỗi mắt có điểm như nhau nên dùng phá hòa ngẫu nhiên, ưu tiên dây dài ở nhóm lớn và đổi đích đầu tiên khi cố tình đi sai. Không tính cùng một chuỗi chuẩn và chuỗi tối thiểu là hai lời giải.

Kết quả thử chiến thuật khác nhau được giữ cả khi thua. Trường hợp hết giờ giữa Swap và bắn phải có trạng thái Lose của game và sự kiện hết giờ, giữ nguyên cú Ready trước đó. Không dùng quy tắc này để cho qua replay thắng. Không diễn giải mốc 120 đạn kỹ thuật thành số giây của Time Attack.

## Tiếp nối thương mại

[Hồ sơ sản phẩm nội bộ EN/VI](GBA09_PLAY_DRAFT.json) khớp ID đang thử, chỉ cấp quyền chơi lại chương 2027 và giao diện. Ngày mở miễn phí không thay đổi. Giá địa phương lấy từ Google Play. Không tự điền giá hoặc thị trường, không kích hoạt sản phẩm. Kiểm tra tệp bằng check_offer.py và kiểm tra nhánh mua bằng SeasonStoreChecks trong host Internal biệt lập. Khi có sản phẩm và bản thử Play hợp lệ, kiểm tra trên hai tài khoản theo [quy trình](GBA09_TECH_LEAD_VI.md). Chưa phát hành hoặc xác nhận sandbox.
