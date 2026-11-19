# PLAN — Fix bug sau playtest 3 người (Radmin + Docker máy host)

> Lập ngày 2026-11-19 · branch đề xuất: `fix/playtest-3p` (tách từ `main`) · Nguồn: báo cáo playtest 14 mục.
> Nguyên tắc: **mỗi bug = 1 commit `fix:`/`feat:` riêng**, test theo checklist ngay sau khi sửa, cuối mỗi đợt chạy **regression smoke** (§5).

## 0. Môi trường test chuẩn (dùng cho mọi đợt)

| Cấu hình | Mục đích |
|---|---|
| **T1** — 1 máy: Editor (host) + ParrelSync clone (client) | Test nhanh từng fix, đọc console 2 bên |
| **T2** — 3 máy thật qua Radmin, Docker ở máy host, `client.env` trỏ IP Radmin | Test cuối mỗi đợt; tái hiện lag thật (lỗi lệch vị trí, kẹt ném, loading) |
| **Build** — Development Build (bật `CheatController`) | Test trên build vì một số lỗi chỉ lộ khi không có Editor fallback |

Trước mỗi đợt: `docker compose up --build -d` (nếu sửa backend), xoá PlayerPrefs của clone nếu test luồng đăng nhập, ghi lại phiên bản build vào bảng §6.

## 1. Phân nhóm & nguyên nhân khả dĩ (đã khảo sát code)

### Nhóm A — Backend / dữ liệu (ít rủi ro, làm trước)

| # | Bug | Nguyên nhân khả dĩ | Hướng fix | File chính |
|---|---|---|---|---|
| A1 | Danh sách **Add friend** truy xuất toàn bộ DB, vẫn hiện người đã là bạn | `FriendController.Search`: có `name` thì `usersQuery.ToListAsync()` (kéo hết bảng Users) rồi lọc trong RAM; không loại `friendIds` | Lọc `Where` ngay trong SQL (`EF.Functions.ILike` theo FullName/Email), loại friendIds + chính mình trước `Take(N)`; N = 20, client có phân trang/“xem thêm” nếu cần | `_Server/.../FriendController.cs:105` |
| A2 | Người **chưa kết bạn** vẫn thấy trạng thái online/offline | `Search` trả `Status`/`CurrentRoomId` thật cho cả `Stranger` | Backend: Stranger/RequestSent → `Status = "Hidden"`, `CurrentRoomId = null`. Client `PlayerItemView`: ẩn chấm trạng thái + nút Join khi không phải bạn | `FriendController.cs`, `PlayerItemView`/`PlayerItemController` |
| A3 | **Leaderboard** không khớp tổng sao ở danh sách level | `User.TotalStars` cộng sao **mọi stage** (kể cả màn chơi cùng bạn khi còn khoá, stage debug/ID cũ đã đổi), còn level list chỉ hiện sao level đã mở & còn tồn tại trong `LevelDatabaseSO` | Thống nhất 1 định nghĩa (xem câu hỏi Q3). Thêm endpoint/migration **tính lại** `TotalStars` từ `UserProgresses` cho dữ liệu cũ; kiểm StageId trùng/lệch giữa client & DB | `GameController.cs:56`, `LeaderboardController.cs`, `LevelProgressData` |
| A4 | **Quên mật khẩu** chưa có | Không có endpoint, không có dịch vụ email | Backend: `POST /api/auth/forgot-password` (sinh OTP 6 số, hạn 10 phút, lưu hash) + `POST /api/auth/reset-password`; gửi mail qua SMTP (cấu hình bằng env, không commit secret). Client: panel ForgotPassword (Email → OTP + mật khẩu mới) từ nút trên LoginView. Tài khoản Google-only thì báo dùng Google | `AuthController`, Application service mới, migration, `AuthClient`, prefab Login |

### Nhóm B — Menu / Lobby / Profile

| # | Bug | Nguyên nhân khả dĩ | Hướng fix | File chính |
|---|---|---|---|---|
| B1 | Đổi tên ở Profile không cập nhật ở menu & lobby | `UserSession.UpdateUsername` chỉ đổi biến tĩnh, **không có event** → MainMenu header không vẽ lại; lobby lấy tên từ `PlayerLobbyState` gửi 1 lần qua `MSG_PLAYER_INFO` | Thêm `UserSession.ProfileChanged` event; MainMenu/Lobby view subscribe; nếu đang trong lobby → gửi lại `SendLocalPlayerInfo()` để host broadcast `MSG_SYNC_PLAYERS`; bạn bè thấy tên mới ở lần tải list kế | `UserSession.cs:144`, `EditProfileController.cs:98`, `MainMenuController`, `LobbyController` |
| B2 | Lobby tự chọn level gần nhất kể cả khi level đó **đang khoá** với host | `LobbyController.PickAutoLevel`: nhánh `lastIndex >= 0` trả `last` mà **không kiểm `Unlocked(last)`** | Bỏ qua `last` nếu chưa mở khoá → rơi về quy tắc “level mở đầu tiên chưa có sao”. Chỉ ghi `LastPlayedLevelData` cho level đã mở khoá với chính mình (hoặc vẫn ghi nhưng lọc khi đọc) | `LobbyController.cs:138-163`, `GameResultReporter.cs:27` |
| B3 | Level khoá nhưng đã chơi (cùng bạn) không hiện số sao | `LevelCardView.Bind(..., unlocked, ..., stars)` ẩn sao khi locked | Card locked vẫn hiện sao đạt được nếu `stars > 0` (badge “đã chơi”), vẫn không cho chọn. Phụ thuộc quyết định Q3 | `LevelListController.cs:139`, `LevelCardView` |

### Nhóm C — Gameplay network (rủi ro cao, cần test 3 máy)

| # | Bug | Nguyên nhân khả dĩ | Hướng fix | File chính |
|---|---|---|---|---|
| C1 | Đặt nguyên liệu lên **CounterTop**: host đúng giữa, client thấy lệch | `CounterTopNetworkAdapter.Server_CarryItem` dùng `SetParent(transform)` thường + `localPosition = _holdPoint.localPosition` chỉ trên server. Client nhận vị trí qua NetworkTransform (interpolate / world-space, có thể còn Rigidbody non-kinematic hoặc `HeldItemFollower` chạy lệch) | Tái hiện T1 → log world pos 2 bên. Hướng: dùng `NetworkObject.TrySetParent` + để client tự snap về holdPoint (giống cơ chế cầm trên tay), hoặc tắt interpolate/teleport khi đặt; đảm bảo `_carrierRef` → kinematic ở client. Áp dụng chung cho mọi carrier đặt đồ (Counter, ChoppingBoard, Stove, Plate/Pot) | `CounterTopNetworkAdapter.cs`, `IngredientNetworkAdapter`, `HeldItemFollower.cs` |
| C2 | Client cầm **đĩa có thức ăn**: UI icon không hướng camera | `FaceCamera` dùng `Camera.main` — client có thể có camera khác tag MainCamera / canvas đĩa bị parent dưới player (rotation) mà `FaceCamera` nằm sai object, hoặc `IngredientCarrierUI` sinh runtime không có `FaceCamera` | Kiểm prefab Plate/IngredientCarrierUI + camera trong Gameplay; gắn `FaceCamera` đúng node canvas trên prefab (không code runtime), đảm bảo chỉ 1 camera `MainCamera` | `FaceCamera.cs`, prefab Plate / IngredientCarrierUI |
| C3 | Hết level, đổi level mà nhân vật **vẫn cầm** nguyên liệu | Nhân vật được tái sử dụng khi Retry/Next/Select Level; `_carryingItem` + child item (pool, `Despawn(false)`) không được reset | Server: trước khi load lại Gameplay (Retry/Next/LevelChange/Return) gọi `Server_ClearCarrying()` trên mọi `PlayerActionNetworkAdapter` → despawn item về pool, reset `_isCarrying`, animator | `PlayerActionNetworkAdapter`, `LevelSummaryButtonController`, `LevelChangeController`, `LobbyNetworkManager` (spawn tái sử dụng) |
| C4 | Return to lobby: client thấy **chính mình** ở vị trí bàn menu, không animation, không khói | Nghi `LobbyCharacterVisualManager` dựng model local trước khi `LobbyPlayers` sync xong (slot của mình = -1 → dùng vị trí menu), hoặc model menu chính (MainMenu) không bị ẩn khi `HasActiveLobbySession`; animator/particle bị `timeScale = 0` hoặc `FreezeGameplayPlayersLocally` đóng băng nhầm model lobby | Tái hiện T1, log thứ tự `EnteredLobby` / `OnPlayerListChanged` / spawn model. Fix: dựng lại visual khi list sync; reset `Time.timeScale = 1` + `PauseController` khi rời Gameplay; ẩn nhân vật menu khi vào lobby | `LobbyCharacterVisualManager`, `LobbyNetworkManager`, `PauseController`, `LevelEndController` (cờ static `HasLevelEnded`) |
| C5 | Không bấm được **Next Level** | `LevelSummaryButtonController` chỉ add listener khi `IsServer` ở spawn; `interactable=false` nếu `FindNextLevel()==null` (list `_levels` trên scene thiếu/lệch level mới), hoặc CanvasGroup/raycast panel chặn (pause timeScale=0 + DOTween) | Tái hiện: kiểm `_levels` vs `LevelDatabaseSO` (nên lấy từ DB thay vì list tay), kiểm raycast bằng EventSystem debugger. Next Level phải tôn trọng unlock (Q3) | `LevelSummaryButtonController.cs:57,93,125` |
| C6 | **Ném** nguyên liệu vào station hay kẹt | `StationTopCatcher` chỉ bắt trong `OnTriggerStay` khi `!isKinematic` + `CanCarry`; trigger mỏng/nhỏ → item tốc độ cao xuyên qua hoặc nằm trên collider rắn của station (ngoài trigger) và đứng yên → kẹt | Tăng chiều cao trigger phủ mặt trên, Rigidbody item `CollisionDetection = ContinuousDynamic`; thêm fallback: item nằm yên trên mặt station > 0.3s mà không được nhận → đẩy ra (reject) hoặc nhận | `StationTopCatcher.cs`, prefab station, prefab ingredient |
| C7 | Loading level: map xuất hiện **bất thình lình** | Màn loading tắt khi scene load xong, nhưng station spawn sau `OnLoadEventCompleted` + player spawn thêm frame | Giữ loading/intro che màn tới khi `LevelLoader.IsCurrentLevelReady` **và** nhân vật của mình đã spawn (client: đếm station/player đã spawn hoặc server gửi `LevelReadyClientRpc`); fade out sau đó | `LevelLoader`, `ConnectionController`, `LevelIntroUIController`, UI loading |

### Nhóm D — Tính năng thêm

| # | Yêu cầu | Hướng làm | File chính |
|---|---|---|---|
| D1 | **Tên người chơi trên đầu** nhân vật | Canvas world-space trên prefab Player (setup trên prefab, có `FaceCamera`), text lấy từ `GameplaySessionData.Snapshot.players` theo owner clientId; `NetworkVariable<FixedString64Bytes>` server ghi khi spawn để late-join/tái sử dụng nhân vật vẫn đúng. Nhân vật dư (1 người nhiều nhân vật) hiện cùng tên | Player.prefab, `PlayerInputNetworkAdapter`/script mới `PlayerNameTag` (Network.Gameplay) |
| D2 | **“Làm thêm debug”** | Chờ làm rõ (Q1). Đề xuất: mở rộng `CheatController` (Dev Build): F-key overlay hiện clientId/ownership/ping RTT, trạng thái `_carryingItem`, `IsCurrentLevelReady`; nút unlock all level, cộng/trừ sao, skip time; log có prefix `[PK]` | `CheatController.cs` |

## 2. Câu hỏi cần chốt trước khi code

- **Q1** “Làm thêm debug” cụ thể là gì? (overlay debug network, cheat unlock level, hay log file để gửi sau playtest?)
- **Q2** Quên mật khẩu gửi OTP qua kênh nào? (SMTP Gmail App Password của tài khoản nhóm — cần ai đó tạo App Password và đưa vào `_Server/.env`) — “và game” trong câu báo cáo nghĩa là gì?
- **Q3** Sao từ level **chưa mở khoá** (chơi cùng bạn): có tính vào leaderboard & hiện trên thẻ level không? Đề xuất: **có tính, có hiện sao trên thẻ khoá**, nhưng không mở khoá màn đó → leaderboard = tổng sao hiển thị ở danh sách level.
- **Q4** Giới hạn danh sách Add friend: 20 người + tìm theo tên là đủ?

## 3. Thứ tự thực hiện (đợt)

| Đợt | Nội dung | Lý do thứ tự | Test cuối đợt |
|---|---|---|---|
| 1 | A1, A2, A3, B2, B3, B1 | Backend + menu, độc lập gameplay, rủi ro thấp | T1 + Postman/curl |
| 2 | C3, C5, C4 | Luồng chuyển level/lobby — dễ gây lỗi dây chuyền nên sửa cùng nhau | T1 → T2 |
| 3 | C1, C2, C6 | Vật lý/vị trí item, cần lag thật | T2 |
| 4 | C7, D1 | Đụng intro/loading + prefab Player | T1 → T2 |
| 5 | A4, D2 | Tính năng mới, nhiều file nhất, phụ thuộc Q1/Q2 | T1 + build |
| 6 | Regression full + cập nhật Docs + bàn giao | | T2 trên Dev Build |

## 4. Test case từng bug (Given / When / Then)

| ID | Bước | Kỳ vọng |
|---|---|---|
| A1 | Tìm với chuỗi rỗng; tìm “a”; DB có > 50 user | ≤ 20 kết quả, không có bạn bè/chính mình; log SQL có `WHERE ... LIMIT` |
| A2 | Mở Add friend khi người lạ online | Không có chấm trạng thái/nút Join; danh sách Friend vẫn hiện trạng thái |
| A3 | Chơi level đã mở (2★) + level khoá cùng bạn (1★) | Tổng ở leaderboard = tổng sao trên danh sách level; chơi lại thấp hơn không giảm |
| A4 | Quên mật khẩu → nhập email → OTP → mật khẩu mới; OTP sai/hết hạn; email không tồn tại; tài khoản Google | Đăng nhập được bằng mật khẩu mới; báo lỗi rõ ràng; không lộ email có tồn tại hay không |
| B1 | Đổi tên ở Profile (đang ở menu / đang trong lobby 3 người) | Header menu đổi ngay; 3 máy thấy tên mới trong slot lobby; leaderboard đổi ở lần tải sau |
| B2 | A (MaxStage=1) chơi level 3 trong phòng B → về menu → A tạo phòng | Phòng của A tự chọn level đã mở, không phải level 3 |
| B3 | Như B2, mở danh sách level của A | Level 3 hiện ổ khoá + số sao đạt được, không chọn được |
| C1 | Client & host đặt nguyên liệu/đĩa/nồi lên Counter, ChoppingBoard, Stove | 3 máy thấy item đúng tâm holdPoint (so world pos qua debug overlay, sai số < 0.02) |
| C2 | Client cầm đĩa có món, xoay đi các hướng | Icon luôn quay về camera trên cả host lẫn client |
| C3 | Cầm nguyên liệu/đĩa/nồi khi hết giờ → Next / Retry / Select Level / Return to Room | Tay trống ở level mới, animation không còn Carry, pool không rò (số item active hợp lý) |
| C4 | Hết level → Return to Room (3 máy), lặp 3 lần | Mọi máy thấy mọi nhân vật đúng slot lobby, animation idle chạy, khói chạy; `Time.timeScale == 1` |
| C5 | Hoàn thành level N (đã mở N+1) → Next Level; level cuối cùng | Chuyển đúng N+1 trên 3 máy; level cuối: nút khoá có lý do rõ |
| C6 | Ném 20 lần vào mỗi loại station từ các khoảng cách | Nhận hoặc bị đẩy văng, không có item đứng kẹt trên station |
| C7 | Vào level từ lobby, Retry, Next (máy chậm qua Radmin) | Không thấy map/station/player hiện dần; loading che đến khi đủ |
| D1 | 3 người + level cần 4 nhân vật; Retry/Next | Tên đúng người trên đầu, quay về camera, không chồng lên icon đồ cầm |
| D2 | Theo phạm vi chốt ở Q1 | Chỉ có trong Editor/Dev Build, không lọt vào Release |

## 5. Regression smoke (chạy cuối mỗi đợt, ~15 phút)

1. Đăng nhập email + Google, auto-login lần 2.
2. Tạo lobby → mời bạn / join bằng mã → Ready → Start (3 người).
3. Một ván đủ chu trình: lấy nguyên liệu → thái → nấu → ra đĩa → giao → rửa đĩa bẩn; pause/resume.
4. Hết giờ → summary → gửi kết quả (kiểm DB `UserProgresses`) → Next Level → Retry → Select Level → Return to Room → Start ván mới.
5. Client rời giữa ván; host rời → client về menu đúng thông báo.
6. Friend: gửi/nhận/accept lời mời, unfriend, mời vào lobby.
7. Console 3 máy: không có Exception/Error mới (đặc biệt `[Invalid Destroy]`, `MissingReference`, `NullReference`).

## 6. Bàn giao

- Mỗi bug: commit riêng, message tiếng Việt có prefix (`fix: ...`), **người dùng tự commit** (Claude chỉ chuẩn bị diff + message).
- Bảng theo dõi trạng thái (cập nhật khi làm):

| ID | Trạng thái | Commit | Test T1 | Test T2 | Ghi chú |
|---|---|---|---|---|---|
| A1, A2, A3, B1, B2, B3 | Đã code (đợt 1) | chưa commit | ☐ | ☐ | Q3: sao level khoá có tính + hiện trên thẻ |
| C3, C4, C5 | Đã code (đợt 2) | chưa commit | ☐ | ☐ | C5: `_levelOrder` scene chỉ có 2 level; C4: client giữ timeScale 0 |
| C1, C2, C6 | Đã code (đợt 3) | chưa commit | ☐ | ☐ | C6 có sửa 8 prefab station + 23 prefab nguyên liệu |
| C7, D1 | Đã code (đợt 4) | chưa commit | ☐ | ☐ | UI đã dựng trên prefab/scene; sửa thêm race spawn nhân vật khi intro pause |
| A4, D2 | Đã code (đợt 5) | chưa commit | ☐ | ☐ | Q1: overlay F3/F4; A4 dùng API lấy lại mật khẩu của nhánh server_be (merge), UI 3 bước |

Checklist test cho nhóm: [TEST-playtest-3p.md](TEST-playtest-3p.md).

- Cập nhật Docs: 02 (B1/B2), 03 (C1/C3/C6/D1), 04 (C4/C7 luồng scene), 06 (A1–A4 endpoint mới).
- Ghi chú vận hành: biến env SMTP mới, migration backend (`docker compose up --build`), lệnh tính lại `TotalStars`.
- Kết thúc: 1 buổi playtest 3 máy theo §4 + §5, đính kèm danh sách lỗi còn lại (nếu có) cho vòng sau.
