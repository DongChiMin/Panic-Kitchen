# Checklist test lại sau đợt fix playtest 3 người

> Ngày 2026-11-19 · đi kèm [PLAN-bugfix-playtest-3p.md](PLAN-bugfix-playtest-3p.md) · Mỗi dòng: làm theo **Bước**, đánh dấu ✅/❌, ghi chú máy nào lỗi + chụp màn hình bảng debug (F3).

## 0. Chuẩn bị (bắt buộc trước khi test)

1. **Mở Unity Editor**, chờ compile xong, Console **không có error đỏ** (đã kiểm ngày 2026-11-19 qua Unity MCP: compile sạch).
2. Backend: `cd _Server && docker compose up -d --build` (có code mới + biến môi trường SMTP).
   - Log khởi động phải có dòng `[Database] TotalStars recalculated, N user(s) fixed.`
   - Quên mật khẩu: chưa cấu hình SMTP thì mã OTP **in ra log** → xem bằng `docker compose logs -f api` (tìm `[PasswordReset]`). Muốn gửi mail thật: thêm vào `_Server/.env` `SMTP_HOST=smtp.gmail.com`, `SMTP_PORT=587`, `SMTP_USER=<gmail nhóm>`, `SMTP_PASS=<App Password 16 ký tự>`, `SMTP_FROM=<gmail nhóm>` rồi `up -d` lại.
3. Build **Development Build** cho 3 máy (bảng debug F3 chỉ có ở Editor/Dev Build). Cùng một bản build cho cả 3 máy (ForceSamePrefabs).
4. Mỗi lần test lỗi mạng, bật **F3** trên cả 3 máy (F4 hiện thêm vị trí đồ trên station).

## 1. Bảng debug (mục "Làm thêm debug")

| # | Bước | Kỳ vọng | KQ |
|---|---|---|---|
| 1.1 | Ở menu bấm F3 | Hiện bảng: Scene, timeScale, FPS, "Netcode: not running" | |
| 1.2 | Trong lobby / gameplay bấm F3 | Role HOST/CLIENT, LocalClientId, RTT (client) / danh sách client + ping (host), số NetworkObject, level, Level ended | |
| 1.3 | Trong gameplay | Mục Characters: owner, (me), đang cầm gì, vị trí | |
| 1.4 | F4 | Danh sách đồ đang nằm trên station + world position — dùng để so host vs client | |
| 1.5 | Bản build Release (không Development) | Không có bảng debug | |

## 2. Bạn bè

| # | Bước | Kỳ vọng | KQ |
|---|---|---|---|
| 2.1 | Tab Add Friend, ô tìm trống | Tối đa **20** người, **không có** người đã là bạn, không có chính mình | |
| 2.2 | Tìm "a", tìm tên có dấu bằng chữ không dấu (vd "nguyen") | Ra kết quả đúng, tối đa 20 | |
| 2.3 | Người lạ đang online | **Không** hiện chữ Online/Offline/In Lobby ở tab Add Friend | |
| 2.4 | Mở Profile người lạ | Không hiện trạng thái; Profile của bạn bè vẫn hiện | |
| 2.5 | Tab Friend List | Bạn bè vẫn hiện trạng thái + nút Join/Invite như cũ | |
| 2.6 | Gửi lời mời → bên kia accept | Người đó biến khỏi tab Add Friend, xuất hiện ở Friend List | |

## 3. Profile / đổi tên

| # | Bước | Kỳ vọng | KQ |
|---|---|---|---|
| 3.1 | Ở menu: Profile → Edit → đổi tên → Save | Tên trên header menu đổi **ngay** (không cần đăng nhập lại) | |
| 3.2 | Đổi avatar | Avatar menu đổi ngay | |
| 3.3 | Đang trong lobby 3 người, 1 người đổi tên | Cả 3 máy thấy tên mới ở ô lobby | |
| 3.4 | Vào ván sau khi đổi tên | Tên trên đầu nhân vật là tên mới | |

## 4. Level list / lobby / leaderboard

| # | Bước | Kỳ vọng | KQ |
|---|---|---|---|
| 4.1 | Tài khoản A (mới mở level 1) vào phòng B, chơi level 3 → về menu → A tự tạo phòng | Phòng của A tự chọn level **A đã mở khoá**, không phải level 3 | |
| 4.2 | A mở danh sách level | Level 3 vẫn có ổ khoá, **hiện số sao đã đạt**, không chọn được | |
| 4.3 | So tổng sao ở danh sách level với Leaderboard | Bằng nhau (Leaderboard = tổng sao tốt nhất mỗi level) | |
| 4.4 | Chơi lại 1 level được ít sao hơn | Tổng sao không giảm | |

## 5. Quên mật khẩu

| # | Bước | Kỳ vọng | KQ |
|---|---|---|---|
| 5.1 | Màn Login có nút "Forgot password?" | Nằm cùng hàng, bên phải nút "Register now" | 
| 5.2 | Bấm → nhập email đã đăng ký → Send code | Toast thông báo; nhận mail (hoặc thấy mã trong log server) | |
| 5.3 | Nhập mã đúng + mật khẩu mới ≥ 6 ký tự → Reset | Toast thành công, popup đóng, đăng nhập được bằng mật khẩu mới, mật khẩu cũ không còn đúng | |
| 5.4 | Mã sai 5 lần | Báo "Too many wrong attempts", phải gửi lại mã | |
| 5.5 | Bấm Send code 2 lần trong 60s | Lần 2 báo chờ 1 phút | |
| 5.6 | Email chưa đăng ký | Vẫn báo "If this email is registered..." (không lộ tài khoản) | |
| 5.7 | Tài khoản đăng nhập Google | Báo dùng Google login | |
| 5.8 | Máy khác đang đăng nhập tài khoản đó | Sau khi reset, refresh token cũ bị thu hồi → lần làm mới token kế tiếp bị yêu cầu đăng nhập lại | |

## 6. Gameplay (bắt buộc 3 máy qua Radmin)

| # | Bước | Kỳ vọng | KQ |
|---|---|---|---|
| 6.1 | Vào level từ lobby | Màn nền kem "Loading kitchen..." che tới khi nhân vật của mình xuất hiện (ngay trong lúc intro), **không** thấy map/station hiện dần; nút Ready của intro bấm được ngay sau khi màn loading tắt | 
| 6.2 | Retry / Next Level / Select Level | Màn loading như 6.1 | |
| 6.3 | Tên trên đầu nhân vật | Đúng tên từng người, tên mình màu vàng, luôn quay về camera, không chồng icon đồ cầm | |
| 6.4 | Level cần 2 nhân vật, chơi 1 người | Cả 2 nhân vật mang tên mình | |
| 6.5 | Client đặt nguyên liệu / đĩa / nồi lên **CounterTop, Stove, Thớt, Crate** | Cả 3 máy thấy đồ nằm đúng tâm (F4: chênh lệch vị trí host/client < 0.02) | |
| 6.6 | Client cầm đĩa có thức ăn, đi xoay các hướng | Dãy icon nguyên liệu trên đĩa luôn quay về camera (cả nồi) | |
| 6.7 | Ném nguyên liệu vào từng loại station (20 lần, nhiều khoảng cách, cả khi station đã có đồ) | Station trống: nhận đồ; station đầy: đồ bị đẩy văng ra; **không** còn đồ đứng kẹt trên mặt station | |
| 6.8 | Ném nguyên liệu vào thùng rác / quầy giao | Như 6.7 | |
| 6.9 | Đang cầm nguyên liệu/đĩa/nồi khi hết giờ → Next Level | Sang level mới tay trống, animation không còn tư thế cầm | |
| 6.10 | Như 6.9 nhưng Retry / Select Level / Return to Room | Như 6.9 | |
| 6.11 | Hết level → summary → **Next Level** | Nút bấm được, cả 3 máy sang level kế tiếp | |
| 6.12 | Next Level liên tiếp 2–3 lần | Mỗi lần sang đúng level kế (không lặp lại level cũ) | |
| 6.13 | Ở level cuối cùng | Nút Next Level bị khoá (mờ) | |
| 6.14 | Hết level → **Return to Room** | **Client** thấy nhân vật của mình đi về đúng ô lobby, animation idle + khói chạy; host & client khác cũng đúng. F3 trên client: timeScale = 1 | |
| 6.15 | Lặp 6.14 ba lần liên tiếp rồi Start ván mới | Mọi thứ bình thường | |

## 7. Regression smoke (~15 phút, chạy sau cùng)

| # | Bước | KQ |
|---|---|---|
| 7.1 | Đăng nhập email + Google; tắt game mở lại → auto-login | |
| 7.2 | Tạo lobby → join bằng mã + mời bạn → Ready → Start (3 người) | |
| 7.3 | 1 ván đủ chu trình: lấy nguyên liệu → thái → nấu → ra đĩa → giao → rửa đĩa bẩn; pause/resume | |
| 7.4 | Hết giờ → kết quả lưu (Profile/level list cập nhật sao) | |
| 7.5 | Client rời giữa ván; host rời → client về menu kèm thông báo | |
| 7.6 | Friend: gửi/nhận/accept, unfriend, mời vào lobby | |
| 7.7 | Console 3 máy (Player.log ở `%USERPROFILE%\AppData\LocalLow\DefaultCompany\<tên game>\Player.log`): không có Exception mới, nhất là `NullReference`, `MissingReference`, `[Invalid Destroy]` | |

## 8. Báo lỗi

Mỗi lỗi ghi: mã dòng (vd 6.7), máy nào (host/client), bước tái hiện, ảnh bảng F3/F4, đoạn Player.log quanh thời điểm lỗi.

## 9. Đã kiểm trên 1 máy (2026-11-19, Unity Editor qua MCP + backend Docker local)

Những dòng dưới **đã pass khi chạy 1 host**; nhóm vẫn chạy lại trên 3 máy vì lỗi gốc chủ yếu xảy ra ở client.

| Dòng | Kết quả 1 máy |
|---|---|
| 0.1 | Compile sạch, console không error/warning mới |
| 1.2–1.4 | Bảng F3/F4 hiện đúng (role, level, nhân vật, vị trí đồ; đã lọc item trong pool) |
| 2.1, 2.3 | API search: 11 kết quả (< 20), toàn bộ `Status = Hidden` |
| 4.3 | Server khởi động: `TotalStars recalculated, 0 user(s) fixed` → DB vốn đúng; lệch là do thẻ level khoá không hiện sao (đã sửa) |
| 5.1–5.3, 5.5–5.6 | Popup hiển thị đúng; tài khoản test: gửi mã → chặn gửi lại 60s → mã sai bị từ chối → mã đúng đổi được mật khẩu → mật khẩu cũ hết hiệu lực |
| 6.1 | Nhân vật spawn ngay trong intro, màn loading tự tắt (trước đây nhân vật chỉ spawn sau countdown — đã sửa) |
| 6.3, 6.4 | Tên "HieuBui" trên đầu; Level 5 (cần 2 chef) cả 2 nhân vật mang tên |
| 6.7 | Nguyên liệu nằm yên (Rigidbody ngủ) lệch tâm trên counter trống → counter tự nhận, đồ về đúng tâm hold point |
| 6.9 | Cầm dưa chuột lúc hết giờ → Next Level → tay trống, `_isCarrying = false`, không còn NetworkObject con |
| 6.11 | Nút Next Level bấm được, Level 4 → Level 5, `Snapshot.MapId` cập nhật |
| 6.14 | Return to Lobby: `timeScale = 1`, nhân vật gameplay despawn hết, chef đứng đúng ô lobby |

Chưa kiểm được trên 1 máy (cần client thật): 2.6, 3.3, 4.1, 5.7–5.8, 6.5, 6.6, 6.12–6.13, 6.15 và toàn bộ §7.
