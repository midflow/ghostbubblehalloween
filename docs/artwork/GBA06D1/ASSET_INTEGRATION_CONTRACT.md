# GBA-06D1 · nhận artwork cho gameplay

## Phạm vi

Original dùng lại bộ Glossy từ 06A. Menu và map ART03 tiếp tục dùng Adventure.Theme. Khi không có lựa chọn hợp lệ, mặc định Original. Không chép tên tet_viet vào save. SeasonSkin đổi bí danh đó sang lunar_new_year. Bản Guest có thêm lựa chọn QA riêng trong QA → hàng Classic/Hall./Tết/Xmas/Off. Chọn trước khi vào game. Khởi động lại bỏ preview. Preview không ghi lựa chọn theme. Đây là bài thử thay phần gameplay trên nền giao diện hiện tại. Phần nền và UI của QA có thể thuộc theme đang chọn. Không dùng ảnh này làm ảnh cửa hàng.

## Gói đầu vào

Giữ nguyên GBA06C_Gemini_Input.zip SHA-256 91aeb5eefab145bc6223f3a33a8a2812e24c05c58b3e41dcc3326c142be392a6. THEME_ASSET_MANIFEST.json trong tài liệu là danh mục mục tiêu và số đo 64 sprite mẫu. Đây không phải manifest để nhập production. Không gắn nhãn approved cho fixture. Chỉ nhập gói GhostBubbleAdventure_GBA06C_ProductionArt_v1.zip sau khi duyệt.

Gốc ZIP chứa THEME_ASSET_MANIFEST.json theo ManifestSchema.json và SHA256SUMS.txt dạng digest, hai dấu cách rồi tên POSIX cho từng file trừ chính bảng hash. Không có thư mục bọc ngoài. Mỗi theme có 18 slot theo WORKLIST, đường dẫn runtime/<theme>/...png. Có thể dùng logic_id như bubble_red, score_cup_back, obstacle, bg_stage_20x9 hoặc slot chuẩn. Nếu cung cấp cả hai phải khớp. Các file sources, preview, docs, tools và github_ready chỉ được đọc để xác minh checksum. Không thực thi mã từ gói. Toàn bộ gói phải hợp lệ trước khi lọc theme. Mọi lỗi đều dừng trước khi đổi tài nguyên.

- Canvas không trim, pivot [0.5,0.5], border trái/dưới/phải/trên. Front/back chung hệ trục 512². Plate 256×128 cần đủ bốn biên 9-slice. Điểm là TMP. Không bake số hoặc chữ. Chỉ kiểm tra cờ và tên có dấu hiệu chứa điểm, cần duyệt bằng mắt.
- Năm bóng 416² @560 PPU. Bề ngang alpha ≥128 là 367–370 px. QA dùng PPU riêng theo bề ngang alpha khác 0 của ảnh tạm, không sửa PNG hoặc collider. Special và obstacle 512² @100. Boo 448² @590. Shooter 448² @100. Bg 1080×2400 @100.
- Xuất Sprite single, full rect, sRGB, bilinear, clamp, alpha transparency, extrude 1, không Read/Write, không mip, ASTC 4×4 trừ stage 6×6. Chưa gộp atlas 06C. Dự toán 4.59 MiB mỗi bộ 18 sprite, chưa gồm atlas, bộ đệm giải nén, bản sao native, HUD, audio hay hiệu ứng. Không suy ra PSS từ dự toán.
- Mỗi gói mới cần bốn bộ số đo gồm pivot và điểm đặt đạn, lòng hũ/độ sâu, vùng chân bệ, vùng co giãn ảnh dài. Chỉ đổi vị trí hiển thị. Không thay nguồn điểm, va chạm, physics hay dữ liệu màn.

## Tái tạo trên macOS

Giữ tối thiểu 30 GB trống. Dùng checkout sạch commit 636b8eb8 hoặc HEAD của PR. Unity 6000.3.28f1 Android, ARM64, IL2CPP, GLES3. Cần Python 3 với Pillow, PyYAML. Giải nén GBA06A_QA_f1c1e21d.zip có hash ghi trong PROJECT_STATUS vào đường dẫn tuyệt đối A. Giải nén một lần GBA06C_Gemini_Input.zip vào C ngoài Assets. Dùng thư mục Guest riêng và đóng Editor trước khi chạy.

    python3 -B Tools/GBA04/restore.py "$A"
    bash Tools/GBA05/stage.sh "$A/05_ARTWORK/ART03"
    python3 -B Tools/GBA06D1/catalog.py "$C" Builds/Validation
    bash Tools/GBA06D1/guest.sh "$C/B/06_isolated_sprites_preview" d1guest
    python3 -B Tools/AuditNative.py Builds/G06/d1guest/GhostBubbleQA.apk

Bản 636b8eb8 dùng để build, công cụ catalog và importer ở HEAD sau build. Chỉ dùng Guest host tách biệt, không tái sử dụng để export Google Play. Sau build, trap chuyển D1Preview khỏi Resources vào thư mục build và khôi phục script. Nếu bị kill, kiểm tra thư mục đó trước khi dùng host. Không sao chép preview vào Assets của dự án chính.

## Nhập sau duyệt

    python3 -B Tools/GBA06D1/import_pack.py validate --package "$ZIP"
    python3 -B Tools/GBA06D1/import_pack.py dry-run --package "$ZIP" --theme tet_viet
    python3 -B Tools/GBA06D1/import_pack.py compare --package "$ZIP"
    python3 -B Tools/GBA06D1/import_pack.py stage --package "$ZIP"
    python3 -B Tools/GBA06D1/import_pack.py import --package "$ZIP" --theme classic
    python3 -B Tools/GBA06D1/import_pack.py rollback --previous "$ABSOLUTE_TRANSACTION"

Bỏ --theme để nhập toàn bộ. Mặc định dùng Builds/G04/sdk/Assets/SweetHalloween/Resources. JSON trả về transaction trong SeasonTransactions ngoài Assets. Lưu stdout làm bằng chứng. Script sao lưu trước khi hoán đổi và chỉ cho rollback nếu tập tin vẫn khớp. Đóng Unity. Kiểm tra thay đổi cục bộ trước khi nhập, nhất là .meta do Editor sinh. Nếu có khác biệt sau import, bảo toàn thư mục và đối chiếu thủ công. Không dùng rollback để ghi đè thay đổi mới. Import không tự bật Christmas trong menu phát hành.
