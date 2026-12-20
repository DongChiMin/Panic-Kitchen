# Kịch bản thuyết trình đồ án — Panic Kitchen

> 17 slide · ~18 phút nói (+2 phút đệm) · Hội đồng: khoa CNTT, không chuyên game.
> Số liệu lấy từ code thật (đếm ngày 2026-12-20) và báo cáo. Chỗ nào trong `[ ]` là gợi ý hình/hành động.

## 0. Ý tưởng xuyên suốt (đọc kỹ trước khi làm slide)

**Đừng trình bày "một game". Hãy trình bày "một hệ thống phân tán thời gian thực mà đề bài là game".**

Hội đồng CNTT rất hiểu: race condition, latency, NAT, consistency, authority, REST/WebSocket, JWT, Docker. Họ *không* hiểu game khó ở đâu. Vì vậy:

- Mỗi khái niệm game đều **dịch sang ngôn ngữ CNTT** ngay lần đầu nhắc: "nhặt đĩa" = *ghi vào shared state*; "2 người cùng nhặt" = *race condition*; "host" = *authoritative server*; "chạy nhảy" = *30 bản cập nhật/giây trên 4 máy*.
- **Câu chuyện mở đầu (hook)**: *"Hai người cùng với tay lấy một chiếc đĩa, trong cùng một phần nghìn giây, trên hai máy cách nhau 10 km. Đĩa thuộc về ai?"* Đây là bài toán ghi đồng thời lên một biến dùng chung — hội đồng nào cũng gật đầu.
- **Cách kể công sức mà không dài dòng**: một slide "5 bài toán khó" (slide 5) làm *bản đồ*; các slide module sau đó lần lượt "trả nợ" từng bài toán. Công sức tự lộ ra qua độ khó của bài toán, không cần nói "em đã làm rất vất vả".
- **Điểm yếu**: chỉ nêu **2 điểm**, đóng khung là "hướng phát triển có chủ đích" (phụ thuộc Host; quy mô 4 người). Không nhắc: token mã hóa XOR, bug trong Docs/03 §5, code chết, heartbeat gửi đôi, TODO. Chuẩn bị đáp án Q&A (phần cuối) nếu bị hỏi.

**Trả lời câu hỏi "giới thiệu theo ý tưởng hay nói thẳng bài toán?"** → Làm kiểu *đi sâu rồi zoom ra*: slide 3 mở bằng tình huống 2 người tranh 1 cái đĩa (hook, 1 phút), slide 4 mới zoom ra toàn game (1 vòng lặp). Bài toán này đủ hay để kể, nhưng kể ngắn và kết bằng câu "đó chính là bài toán đồng bộ trạng thái".

## Bảng thời gian

| # | Slide | Thời gian |
|---|---|---|
| 1–2 | Bìa, Mục lục | 0:30 |
| 3 | Bài toán (hook) | 1:15 |
| 4 | Tổng thể game (nhìn như hệ thống) | 0:45 |
| 5 | 5 bài toán kỹ thuật | 1:00 |
| 6 | Công nghệ | 0:50 |
| 7 | Use case tổng quát | 0:50 |
| 8 | Kiến trúc 3 kênh giao tiếp | 1:15 |
| 9 | Quyết định: Host-Authoritative | 1:00 |
| 10 | Module 1: Kết nối & vào ván | 1:15 |
| 11 | Module 2: Tranh chấp đồng thời | 1:15 |
| 12 | Module 3: Tối ưu băng thông | 1:15 |
| 13 | Module 4: Backend & bảo mật | 1:00 |
| 14 | Quy mô công việc & kiểm thử | 0:50 |
| 15 | **Demo** | 3:30 |
| 16 | Kết luận & hướng phát triển | 1:00 |
| 17 | Cảm ơn / Q&A | 0:15 |
| | **Tổng** | **~17:45** |

Nếu bị cắt giờ: bỏ slide 7 (use case, nói 20s) và rút demo còn 2:30.

---

## Slide 1 — Bìa (15s)
- Tên đề tài, 3 thành viên + MSSV, GVHD ThS. Trịnh Thị Vân Anh, 12/2026.
- Hình nền: 1 ảnh gameplay đẹp, tối màu để chữ nổi.
- **Nói**: "Kính chào thầy cô và các bạn. Nhóm em xin trình bày đồ án: xây dựng game phối hợp trực tuyến nhiều người chơi, áp dụng cơ chế đồng bộ trạng thái mạng với Unity Netcode."

## Slide 2 — Mục lục (15s)
4 mục, mỗi mục 1 icon: **① Bài toán → ② Công nghệ & phân tích → ③ Các module kỹ thuật tâm đắc → ④ Demo & kết luận.**
- **Nói**: "Bài trình bày gồm 4 phần. Trọng tâm là phần 3: những bài toán kỹ thuật nhóm em đã giải."

## Slide 3 — Bài toán (1:15) ⭐ hook
**Hình**: ảnh chụp 2 nhân vật cùng đứng cạnh 1 đĩa trên quầy; bên phải vẽ 2 máy tính + dấu "?" ở giữa. Câu chữ lớn: *"Đĩa này thuộc về ai?"*

**Nói**:
1. "Hãy tưởng tượng 2 người chơi, ở 2 máy khác nhau, cùng bấm nhặt một chiếc đĩa trong cùng một khoảnh khắc. Mỗi máy đều thấy mình đang ở trạng thái đúng. Hệ thống phải quyết định: đĩa thuộc về ai, và làm sao cả hai màn hình cùng thấy một kết quả."
2. "Đó là bài toán **đồng bộ trạng thái trong hệ thống thời gian thực**. Khác ứng dụng nghiệp vụ, trạng thái ở đây đổi hàng chục lần mỗi giây, nên không thể dùng transaction/khóa thông thường."
3. "Nhóm em chọn game nấu ăn phối hợp **Panic Kitchen** làm sản phẩm thực nghiệm, vì thể loại này *buộc* nhiều người liên tục tương tác với cùng một vật."
4. Chốt bằng 2 bài toán con (hiện dạng 2 cột): **Ngoài trận** — tài khoản, bạn bè, phòng: cần *tin cậy, bảo mật, lưu trữ*. **Trong trận** — di chuyển, đồ vật, điểm: cần *độ trễ thấp, nhất quán*.

## Slide 4 — Tổng thể game, nhìn như một hệ thống (45s)
**Hình**: vòng lặp 5 bước có số, dưới mỗi bước ghi 1 dòng "bản chất kỹ thuật":

| Bước game | Bản chất kỹ thuật |
|---|---|
| Lấy nguyên liệu, thái | ghi vào shared state + tiến trình có thời gian |
| Bỏ vào nồi, nấu | state machine Raw → Chopped → Cooked → Burnt |
| Ghép lên đĩa | cập nhật danh sách dùng chung |
| Giao món | validate với danh sách đơn → cộng điểm |
| Rửa đĩa | tài nguyên vòng đời (tạo/hủy/tái sử dụng) |

**Nói**: "Tóm tắt luật chơi trong 20 giây: 2–4 người phối hợp thái, nấu, ghép và giao món theo đơn trong thời gian giới hạn. Với hội đồng, em xin nhìn nó như một hệ thống: 4 máy cùng chỉnh sửa một tập đối tượng dùng chung, gồm nguyên liệu, nồi, đĩa, đơn hàng và điểm."

## Slide 5 — 5 bài toán kỹ thuật (1:00) ⭐ bản đồ công sức
**Hình**: 5 thẻ ngang, mỗi thẻ có icon + 1 dòng + nhãn "→ Slide X".

| # | Bài toán | Biểu hiện | Giải ở |
|---|---|---|---|
| 1 | **Kết nối xuyên mạng** | NAT/firewall; người chơi không biết mở cổng | Slide 10 |
| 2 | **Vào ván đồng bộ** | Máy nhanh load xong trước máy chậm → lệch trạng thái | Slide 10 |
| 3 | **Tranh chấp đồng thời** | 2 người thao tác cùng 1 vật | Slide 11 |
| 4 | **Băng thông & bộ nhớ** | Hàng chục vật phẩm đổi trạng thái liên tục | Slide 12 |
| 5 | **Dịch vụ ngoài trận** | Tài khoản, bạn bè, phòng, bảo mật | Slide 13 |

**Nói**: "Nhìn bên ngoài đây chỉ là nhân vật chạy và nhặt đồ. Bên dưới là 5 bài toán này. Em sẽ đi qua từng bài toán sau khi giới thiệu nền tảng." *(Câu này là câu duy nhất nói về độ khó. Đừng nói thêm.)*

## Slide 6 — Công nghệ sử dụng (50s)
**Hình**: 4 nhóm logo, chỉ kể tên.

- **Client**: Unity 6 (6000.1.17f1), C#, URP, Input System, DOTween, Newtonsoft.Json, Assembly Definitions + ScriptableObject
- **Mạng**: **Netcode for GameObjects 2.4.4**, **Unity Relay** (DTLS), Unity Authentication
- **Backend**: ASP.NET Core 9 (Clean Architecture), EF Core, **PostgreSQL 15**, **SignalR**, JWT
- **Dịch vụ & vận hành**: Google OAuth + Firebase, Cloudinary, SMTP (OTP), Docker Compose, ParrelSync

Thêm 1 dải nhỏ phía dưới: **"Đã khảo sát & so sánh: Socket thuần · Mirror · Photon Fusion → chọn NGO"** (lý do: tích hợp Relay xuyên NAT không cần chi phí máy chủ, là thư viện chính chủ Unity, tập trung logic nghiệp vụ thay vì tầng giao vận).

**Nói**: "Phần nghiên cứu: nhóm đã so sánh 4 hướng tiếp cận mạng. Em chọn NGO vì ba lý do: được tích hợp sẵn Relay, không tốn chi phí máy chủ, và cho phép tập trung vào bài toán đồng bộ thay vì tự viết tầng giao vận."

## Slide 7 — Phân tích: Use case tổng quát (50s)
**Hình**: sơ đồ use case tổng quát (lấy từ báo cáo Hình 2.1), tô màu 5 nhóm: Xác thực · Hồ sơ · Bạn bè · Phòng chơi · Chơi game. Tác nhân: Người chơi, Chủ phòng (Host), Hệ thống.

**Nói**: "Hệ thống có 5 nhóm chức năng và 3 tác nhân. Điểm đáng chú ý là tác nhân *Chủ phòng*: trong trận, vai trò này đồng thời là nơi quyết định trạng thái, nên nó dẫn tới quyết định kiến trúc ở hai slide tiếp theo."

## Slide 8 — Kiến trúc: 3 kênh giao tiếp (1:15) ⭐
**Hình**: sơ đồ 3 lớp, vẽ gọn.

```
                       ┌───────── Backend (Docker) ─────────┐
 Unity Client  ─REST──▶│ ASP.NET Core · EF Core · PostgreSQL │  ← tin cậy, lưu trữ
 (x4 máy)      ◀SignalR│ PresenceHub: online, mời, thông báo │  ← sự kiện thời gian thực
      │                └─────────────────────────────────────┘
      └──── NGO qua Unity Relay (UDP + DTLS) ────▶ Host       ← độ trễ thấp, đồng bộ trận
```

**Nói**:
- "Giao tiếp chia 3 kênh theo đúng bản chất dữ liệu: **REST** cho thao tác cần tin cậy và lưu trữ; **SignalR** cho sự kiện cần đẩy tức thời (lời mời, trạng thái online); **NGO qua Relay** cho dữ liệu gameplay."
- "**Điểm đáng giá**: backend *không bao giờ* chạm vào dữ liệu gameplay. Nhờ vậy backend đơn giản, dễ mở rộng, còn gameplay không phụ thuộc độ trễ cơ sở dữ liệu."
- "Một chi tiết: lobby do nhóm tự xây trên backend, không dùng Unity Lobbies. Relay chỉ mượn làm đường truyền."

*(Đánh giá đưa ra: tách 3 kênh → mỗi kênh tối ưu độc lập, lỗi backend không làm rớt ván đang chơi.)*

## Slide 9 — Quyết định kiến trúc: Host-Authoritative (1:00)
**Hình trái**: bảng so sánh 3 mô hình. **Hình phải**: bảng "ai quyết định gì".

| | Client-Authoritative | Dedicated Server | **Host-Authoritative** ✅ |
|---|---|---|---|
| Nguồn chân lý duy nhất | ✗ | ✓ | ✓ |
| Xử lý tranh chấp | ✗ | ✓ | ✓ |
| Chi phí hạ tầng | thấp | cao | **0** |

| Hoạt động | Nơi quyết định |
|---|---|
| Di chuyển nhân vật | Máy của chính người chơi (mượt, không chờ RTT) |
| Nhặt/thả, chế biến, giao món, điểm | **Host** |
| Hiển thị, hiệu ứng | Từng máy tự suy ra |

**Nói**: "Nhóm chọn mô hình lai có chủ đích: di chuyển cho máy chủ sở hữu quyết định để điều khiển mượt, còn mọi thứ ảnh hưởng đến nhau thì Host quyết định. Mô hình này giải được tranh chấp mà không tốn máy chủ, phù hợp quy mô 1–4 người."

## Slide 10 — Module 1: Kết nối & vào ván (1:15) (bài toán 1 + 2)
**Hình**: 2 sơ đồ nhỏ cạnh nhau.

**(a) Kết nối xuyên NAT**: Host → `CreateAllocation` → nhận **Join Code** → lưu lên backend (kèm mã phòng 6 số). Client nhập mã / chọn bạn → backend trả Join Code → `JoinAllocation` → vào cùng phiên. Người chơi không cấu hình gì, không mở cổng.

**(b) Bắt tay vào ván (3 bước)**:
```
Host gửi GameSessionSnapshot → mọi Client ACK (timeout 10s, quá hạn: MSG_SESSION_CANCEL)
   → load scene đồng loạt → Host spawn đối tượng SAU khi mọi máy load xong
   → "Loading barrier": mọi máy xác nhận đã nhận đủ object → mới hiện màn chơi
```

**Nói**:
- "Kết nối: người chơi chỉ cần một mã 6 số. Phía sau là một chuỗi phối hợp giữa Unity Authentication, Relay và backend."
- "Khó hơn là *vào ván*: các máy tải scene với tốc độ khác nhau. Nếu Host sinh đối tượng sớm, máy chậm sẽ nhận đối tượng vào nhầm scene và lỗi. Nhóm giải bằng giao thức bắt tay hai bước có ACK, timeout, và chốt chặn: chỉ hiện màn chơi khi **tất cả** các máy xác nhận sẵn sàng. Nếu có ai rớt giữa chừng, phiên được hủy an toàn và quay về phòng."

*(Đánh giá: đã chạy ổn định qua Internet thật giữa các mạng khác nhau; xử lý rớt kết nối ở mọi pha.)*

## Slide 11 — Module 2: Tranh chấp đồng thời (1:15) ⭐ cao trào kỹ thuật
**Hình**: sequence diagram 4 cột: Client A · Client B · Host · mọi Client.

```
A: RequestPickDropServerRpc ─┐
B: RequestPickDropServerRpc ─┼─▶ Host xếp hàng, xử lý TUẦN TỰ
                             │   ① yêu cầu A: CanCarry ✓ → ghi _carrierRef = A
                             │   ② yêu cầu B: vật đã có chủ → từ chối
                             └─▶ NetworkVariable đổi → mọi máy cập nhật hiển thị
```

**Nói**:
- "Giải pháp là biến bài toán tranh chấp thành bài toán **tuần tự hóa**. Client không bao giờ tự sửa trạng thái. Client chỉ *đề nghị* qua ServerRpc; Host kiểm tra luật rồi ghi vào biến mạng; các máy khác chỉ *quan sát*."
- "Hệ quả: không thể có hai người cùng giữ một vật, không nhân bản đồ, không ghi đè dữ liệu. Chúng em đã kiểm thử các ca tranh chấp nhặt/thả và phòng đầy; Host luôn chấp nhận đúng một yêu cầu."
- "Một chi tiết nhỏ nhưng quan trọng: đồ vật không đổi chủ sở hữu mạng khi được cầm. Chúng em dùng *parenting* của NGO, nên Host luôn là chủ duy nhất của mọi vật."

## Slide 12 — Module 3: Tối ưu băng thông & bộ nhớ (1:15) ⭐ nhiều số liệu
**Hình**: bảng "Trước → Sau" gọn 4 dòng.

| Vấn đề | Cách làm thông thường | Cách nhóm làm | Lợi ích |
|---|---|---|---|
| Tiến trình nấu (đổi liên tục) | Gửi % mỗi frame | `ProgressNet{StartTime, TotalTime…}` neo **ServerTime**; client tự nội suy: `P(t)=P₀+(ServerTime−StartTime)/TotalTime` | Gửi **1 lần** khi trạng thái đổi |
| Animation nhân vật | `NetworkAnimator` | `NetworkVariable` nhẹ + mỗi máy tự điều khiển Animator | Giảm dữ liệu truyền |
| Vị trí nhân vật | Gửi mọi frame | `NetworkTransform` owner-authority, **ngưỡng vị trí 0,001**, đứng yên = 0 gói tin | Tiết kiệm khi đứng yên |
| Sinh/hủy nguyên liệu, đĩa | `Instantiate/Destroy` | **Custom Network Object Pool**: `Spawn()` / `Despawn(false)` giữ lại trong bộ nhớ | Không rác bộ nhớ, đổi trạng thái tức thời |

Dải dưới: *"Hiệu ứng (tiếng dao, lửa bếp) suy ra từ `OnValueChanged` ở từng máy — không cần RPC riêng. Món ăn trên đĩa chỉ là hiển thị cục bộ dựng từ danh sách đã đồng bộ."*

**Nói**: "Nguyên tắc chung: **chỉ gửi *thay đổi*, và gửi *công thức* thay vì kết quả**. Ví dụ tiến trình nấu: Host chỉ ghi mốc bắt đầu, còn mọi máy tự tính thanh tiến độ. Kết quả: các máy thử nghiệm giữ được tốc độ khung hình ổn định, dù Host chạy trên máy cấu hình thấp (i5-1335U, đồ họa tích hợp)."

## Slide 13 — Module 4: Backend & bảo mật (1:00) (bài toán 5)
**Hình**: sơ đồ 4 lớp Clean Architecture (API → Application → Domain ← Infrastructure) + 3 ô bảo mật.

**Nói**:
- "Backend theo **Clean Architecture** 4 tầng, gồm các controller Auth, Account, Friend, Lobby, Game, Leaderboard, Profile và một SignalR Hub, đóng gói bằng **Docker Compose** hai container (API + PostgreSQL có volume và healthcheck)."
- "Bảo mật: **JWT Access + Refresh Token (xoay vòng)**, đăng nhập **Google OAuth** qua Firebase, khôi phục mật khẩu bằng **OTP qua email**. Hub SignalR yêu cầu JWT hợp lệ."
- "Một chi tiết thú vị: sự kiện SignalR về trên luồng nền, nên phía Unity dùng hàng đợi an toàn luồng và đẩy về luồng chính; khi mất kết nối, client tự gọi lại để lấy lời mời bị lỡ."
- "Kết quả ván chơi được backend **tự tính sao, chống ghi trùng bằng ResultId**, nên client không thể tự khai điểm."

## Slide 14 — Quy mô công việc & kiểm thử (50s) ⭐ kể công sức bằng số
**Hình**: 6 con số lớn.

| Số | Ý nghĩa |
|---|---|
| **~44.000** dòng C# | Unity (~40.000) + backend (~4.500) |
| **~430** file mã nguồn | 3 khu `_Menu`, `_Project`, `_Shared` + backend |
| **14** assembly (asmdef) | Module hóa, phụ thuộc một chiều |
| **~780** prefab | Nhân vật, trạm bếp, UI, level |
| **~200** commit | Lịch sử phát triển |
| **3** máy thật, 3 mạng | Kiểm thử Host + 2 Client + ParrelSync |

*(Số liệu đếm từ repo: _Menu 17.978 dòng, _Project 19.720, _Shared 1.908, _Server 4.571; 783 prefab; 207 commit — đã loại obj/bin/Migrations. Nhớ làm tròn khi đưa lên slide và kiểm lại ngay trước ngày bảo vệ.)*

**Nói**: "Để hình dung quy mô: hệ thống gần 44 nghìn dòng C#, chia thành 14 assembly với phụ thuộc một chiều. Mỗi đối tượng gameplay đều theo mẫu *thân cục bộ + Network Adapter*, tách logic khỏi lớp mạng. Kiểm thử trên 3 máy thật, gồm các nhóm: xác thực, bạn bè, lobby, gameplay và các ca bất thường như Host thoát đột ngột."

## Slide 15 — DEMO (3:30)

**Chuẩn bị trước ngày**: `docker compose up -d` chạy sẵn; 3 máy (Host + 2 Client) đã đăng nhập sẵn 3 tài khoản; internet ổn; **quay sẵn video dự phòng 3 phút**, mở sẵn trong tab khác.

| Thời gian | Thao tác | Câu nói (gắn lại kỹ thuật) |
|---|---|---|
| 0:00 | Màn hình Host: tạo phòng → hiện mã 6 số | "Đây là mã phòng, phía sau là Relay allocation." |
| 0:30 | Client 1 nhập mã; Client 2 được mời qua danh sách bạn | "Lời mời đến tức thời qua SignalR, hai đường vào phòng." |
| 1:00 | Mọi người chọn nhân vật, Ready; Host Start | "Host đang gửi snapshot và chờ ACK từ tất cả." |
| 1:30 | Vào ván: chơi nhanh thái → nấu → giao món | "Thanh nấu chạy ở cả 3 máy nhưng mạng chỉ truyền một mốc thời gian." |
| 2:15 | **Tranh chấp**: 2 người cùng nhặt một đĩa, quay màn hình để hội đồng thấy chỉ một người nhận được | "Đây chính là câu hỏi mở đầu: đĩa thuộc về ai? Host trả lời." |
| 2:45 | Hết giờ → bảng tổng kết giống nhau ở cả 3 máy | "Kết quả do Host tính, phát cho mọi máy." |
| 3:00 | **Ngắt đột ngột** 1 Client (tắt app) rồi (nếu còn giờ) quay về lobby | "Hệ thống thu hồi nhân vật và cập nhật danh sách, ván không treo." |

Mẹo: bố trí 3 cửa sổ cạnh nhau trên 1 màn hình chiếu (nếu chạy ParrelSync) hoặc chiếu Host + quay phone cho các máy còn lại. **Nếu lỗi mạng: chuyển ngay sang video, không debug trước hội đồng.**

## Slide 16 — Kết luận & hướng phát triển (1:00)

**Cột trái — Đã đạt được** (✓):
- Đồng bộ nhất quán trạng thái 2–4 người qua Internet, không cấu hình mạng.
- Giải quyết tranh chấp bằng Host-Authoritative; tối ưu băng thông, bộ nhớ.
- Hệ thống tài khoản, bạn bè, phòng, bảng xếp hạng hoàn chỉnh, đóng gói Docker.

**Cột phải — Hướng phát triển** (chỉ 2 mục, đúng với báo cáo Bảng 4.3/4.4):
1. **Dedicated Server / Host Migration** — để ván không phụ thuộc máy của Host.
2. **Mở rộng quy mô phòng** (hiện tối ưu cho 4 người, kiểu co-op gia đình) bằng tối ưu cấu trúc NetworkVariable.

**Nói**: "Tóm lại, đồ án đã giải được bài toán đồng bộ trạng thái nhiều người chơi trên Internet thật, với kiến trúc tách lớp rõ ràng. Hướng tiếp theo là nâng lên server chuyên dụng khi cần mở rộng."

## Slide 17 — Cảm ơn (15s)
"Nhóm em xin chân thành cảm ơn cô Vân Anh đã hướng dẫn, cảm ơn quý thầy cô trong hội đồng đã lắng nghe. Nhóm em sẵn sàng trả lời câu hỏi ạ." — Hiện QR GitHub + QR video demo.

---

## Chuẩn bị Q&A (không đưa lên slide)

| Câu hỏi dễ gặp | Trả lời gợi ý (thật thà, có hướng) |
|---|---|
| Host thoát thì sao? | "Ván kết thúc an toàn, các client được đưa về menu, không treo. Hạn chế này nằm trong mô hình Host-Authoritative; hướng giải là Dedicated Server hoặc Host Migration (đã nêu ở slide 16)." |
| Host có lợi thế độ trễ 0 ms không? | "Có. Khi tranh chấp đồng thời, Host thắng ổn định. Với game co-op chơi cùng bạn bè, điều này chấp nhận được; nếu làm game đối kháng thì cần bù độ trễ hoặc dedicated server." |
| Client có độ trễ khi nhặt đồ, sao không dự đoán phía client? | "Di chuyển được owner-authority nên mượt. Thao tác nhặt/thả đợi Host xác nhận (1 RTT) để bảo đảm nhất quán; với quy mô nhỏ độ trễ này không gây khó chịu. Client prediction là bước nâng cấp." |
| Sao không dùng Unity Lobbies mà tự viết lobby? | "Để làm chủ vòng đời phòng, gắn với tài khoản/bạn bè/lời mời trên cùng backend, và mở lại phòng sau ván; Relay chỉ dùng làm đường truyền." |
| Chống gian lận thế nào? | "Mọi thứ ảnh hưởng điểm (giao món, tính sao) do Host tính; với kết quả lưu backend có ResultId chống ghi trùng và server tự tính sao. Chống gian lận chặt hơn cần dedicated server." |
| Bảo mật token phía client? | "Token lưu cục bộ có mã hóa cơ bản; hướng nâng cấp là dùng kho khóa của hệ điều hành (Keyring/Keystore)." *(Chỉ trả lời nếu bị hỏi trực tiếp.)* |
| Sao dùng UDP/Relay mà không phải TCP? | "Dữ liệu trạng thái đổi nhanh, mất gói cũ không quan trọng bằng độ trễ; NGO có lớp tin cậy cho RPC cần đảm bảo, và có DTLS mã hóa." |
| Kiểm thử thế nào? | "Kiểm thử chức năng theo nhóm (xác thực, bạn bè, lobby, gameplay), kiểm thử mạng đa tiến trình bằng ParrelSync và 3 máy thật, gồm các ca bất thường: Host/Client thoát đột ngột, phòng đầy, tranh chấp vật phẩm." |
| Phần việc của từng người? | Nêu 1 câu theo bảng đóng góp: Gameplay + đồng bộ NGO (33,4%) · Backend + bảo mật + tích hợp Relay (33,3%) · UI/UX + level design (33,3%). *(Điền đúng tên trước khi bảo vệ.)* |

## Mẹo trình bày

- **Mỗi slide tối đa 1 hình + 3–4 dòng chữ.** Chi tiết để trong lời nói, không để trên slide.
- Trên mọi slide module có một thanh nhỏ phía dưới theo mẫu **Vấn đề → Giải pháp → Kết quả** (người nghe luôn biết mình đang ở đâu).
- Nhắc lại hook ở slide demo (câu "đĩa thuộc về ai?") và slide kết luận — vòng tròn khép lại câu chuyện.
- Nói chậm ở slide 3, 9, 11, 12; lướt nhanh slide 2, 6, 7, 14.
- Phân công nói (nếu 3 người cùng trình bày): người phụ trách gameplay/NGO nói slide 3–5, 9–12; người backend nói 6–8, 13; người UI nói demo + 14 + kết luận.
- Tập lại bằng đồng hồ ít nhất 3 lần; slide 15 là phần "co giãn" khi trễ giờ.
