# Kịch bản thuyết trình v2 — Panic Kitchen

> Thông điệp xuyên suốt: **From Gameplay to a Real-time Multiplayer System** — từ một trải nghiệm game đến một hệ thống multiplayer hoàn chỉnh.
> *Gameplay tạo nhu cầu tương tác → tương tác tạo bài toán đồng bộ → đồng bộ đòi hỏi kiến trúc giao tiếp mạng → kết nối nhiều người đòi hỏi hệ thống tổ chức phiên → tất cả phối hợp thành một sản phẩm.*
>
> 22 slide · **~24 phút** (demo 3,5 phút): đang VƯỢT mức 20 phút. Cách rút về ~20 phút: xem dòng "Nếu bị cắt giờ" ở bảng thời gian bên dưới.
> Mọi chi tiết kỹ thuật bên dưới đã đối chiếu với code (`PlayerInputNetworkAdapter.cs`, `PotNetworkAdapter.cs`, `OrderManager.cs`, `LevelTimerUIController.cs`, `ProgressNet.cs`) và Docs/04, Docs/06.

## 0. Cách kể (áp dụng cho mọi slide)

1. **Mỗi bài toán kể theo một khuôn cố định**, gồm 5 mục. Dùng cùng khuôn để hội đồng luôn biết mình đang ở đâu:
   **① Tình huống trong game → ② Câu hỏi đặt ra → ③ Các hướng đã cân nhắc → ④ Giải pháp (luồng) → ⑤ Cơ chế NGO dùng + kết quả.**
2. **Không giới thiệu "tính năng NGO" trước.** Luôn đặt câu hỏi trước, đến khi cần mới giới thiệu RPC / NetworkVariable / NetworkTransform như *công cụ trả lời câu hỏi đó*.
3. **Chọn 3 bài toán phân tích sâu** (đánh dấu 🔍): **Input & hành động**, **Progress theo thời gian**, **Vào ván đồng bộ**. Các hệ thống còn lại trình bày vừa đủ để thấy kiến trúc.
4. **Phân biệt rõ vai trò từng dịch vụ**, không gom thành một khối "Backend": *Relay chỉ chuyển tiếp mạng · Lobby/Friends/Account do backend riêng của nhóm · Unity Authentication chỉ cấp quyền cho Relay.*
5. **Kiến trúc tổng quan xuất hiện 2 lần**: bản đơn giản ở slide 7 (công nghệ và kiến trúc sơ bộ), bản hoàn chỉnh ở slide 19.
6. **Có video ngắn ở đầu (slide 3) để tạo tò mò, demo 3 máy đầy đủ ở slide 21 để xác nhận.**

## Bảng thời gian

| Chương | Slide | Thời gian |
|---|---|---|
| Mở đầu | 1–2 | 0:30 |
| **Chương 1 — Trải nghiệm** | 3–4 | 1:50 |
| **Chương 2 — Đồng bộ** (5–8: nguyên tắc và công cụ; 9–13: 5 case áp dụng NGO) | 5–13 | 11:15 |
| **Chương 3 — Hệ sinh thái** (14: mở chương; 15–18: Main Menu theo trình tự đăng nhập → bạn bè → lobby → vào ván) | 14–18 | 4:15 |
| **Chương 4 — Tổng kết** | 19–20 | 2:20 |
| **Demo 3 máy** | 21 | 3:30 |
| Cảm ơn | 22 | 0:10 |
| **Tổng** | | **~23:50** |

**Nếu bị cắt giờ (để về ~20 phút)**: (1) gộp slide 10 vào slide 9 và nói gọn, tiết kiệm ~1:00; (2) rút slide 13 (sự kiện và pool) còn 30 giây, tiết kiệm ~1:05; (3) nói slide 15–17 mỗi slide ~40 giây, và slide 18 còn 30 giây, tiết kiệm ~1:00; (4) demo còn 2:30, tiết kiệm 1:00; (5) gộp slide 22 (Cảm ơn) vào slide 21. **Không rút slide 8** (🔴 phần bắt buộc).

---

# MỞ ĐẦU

## Slide 1 — Bìa (15s)
- Tên đề tài, 3 thành viên + MSSV, GVHD ThS. Trịnh Thị Vân Anh, 12/2026.
- **Dòng phụ**: *From Gameplay to a Real-time Multiplayer System.*
- **Nói**: "Kính chào thầy cô và các bạn. Nhóm em xin trình bày đồ án: xây dựng game phối hợp trực tuyến nhiều người chơi, áp dụng cơ chế đồng bộ trạng thái mạng với Unity Netcode."

## Slide 2 — Nội dung trình bày (15s) *(phương án B: mục lục theo tên phần)*
4 chương, mỗi chương 1 thẻ:
- **Chương 1 — Trải nghiệm**: game là gì, chơi thế nào
- **Chương 2 — Đồng bộ**: làm sao mọi máy thấy cùng một căn bếp
- **Chương 3 — Hệ sinh thái**: làm sao rất nhiều máy tìm thấy nhau và vào cùng một ván
- **Chương 4 — Tổng kết**: hệ thống logic đồ sộ, kết quả, hướng phát triển
- (Dải cuối) **Sau đó: Demo 3 máy thật**

---

# CHƯƠNG 1 — TRẢI NGHIỆM

## Slide 3 — Panic Kitchen là gì? (35s) 🎬
**Tiêu đề (có ghi chương)**: "Chương 1 · Panic Kitchen: ba người, ba máy, một căn bếp"
- **Hình**: **video loop 10–15 giây** chiếm gần hết slide (cảnh 3 người cùng nấu, giao món, có đồng hồ và điểm).
- **Chữ (3 dòng ngắn, đặt dưới video)**: *Game nấu ăn co-op 2–4 người · mỗi người một máy, ở các mạng khác nhau · phải phối hợp để hoàn thành đơn hàng.*
- **Nói**: "Đây là Panic Kitchen. Nhóm em xin mở đầu bằng 15 giây trải nghiệm thực tế. Hãy để ý: ba người này đang ngồi ở ba máy khác nhau, nhưng thấy cùng một căn bếp."

## Slide 4 — Luật chơi và các thành phần (1:15)
**Tiêu đề (có ghi chương)**: "Chương 1 · Một màn chơi diễn ra thế nào?"
**Hình**: **bên trái là video loop gameplay** (dùng lại clip slide 3 hoặc quay clip khác) chạy liên tục trong lúc nói; bên phải 4 thẻ nhỏ: Mục tiêu · Thành phần · Chu trình món ăn · Kết thúc màn.
**Dải dưới**: *Mọi thứ vừa nêu đều là trạng thái dùng chung… Vậy nếu bốn người ở bốn nơi cùng chơi, làm sao ai cũng thấy y hệt nhau?*

**Nói** (chỉ vào video khi nhắc từng trạm): "Em xin giải thích luật chơi, vừa nói vừa nhìn hình. **Mục tiêu**: làm ra các món theo đơn hàng trong thời gian giới hạn; đơn mới đến đều và mỗi đơn có hạn. **Trạm bếp**: kho nguyên liệu, thớt, nồi và bếp, đĩa, bồn rửa, quầy giao. Mỗi món đi một vòng: lấy, thái, nấu, ghép lên đĩa, giao, rồi đĩa bẩn quay lại để rửa. **Hết giờ**, hệ thống tính điểm, xếp hạng 0 đến 3 sao, đủ sao mới qua màn tiếp. Giờ mời thầy cô nhìn lại đoạn video: từng nguyên liệu, nồi, đĩa, đơn hàng, điểm và đồng hồ, tất cả đều là **trạng thái dùng chung**. *(Dừng một nhịp.)* **Vậy nếu bốn người ở bốn nơi cùng chơi, làm sao ai cũng thấy y hệt nhau?**"

*(Hai câu in đậm cuối là cầu nối sang slide 5: đừng bỏ, và đừng chuyển slide ngay, dừng khoảng 2 giây.)*

---

# CHƯƠNG 2 — ĐỒNG BỘ

## Slide 5 — Thách thức: multiplayer real-time (1:10)
**Tiêu đề (có ghi chương)**: "Chương 2 · Thách thức: bốn máy, bốn mạng, một căn bếp chung"
**Hình**: 3 thẻ cạnh nhau, mỗi thẻ có ảnh ví dụ ở trên và sơ đồ giao tiếp mạng ở dưới:

| | Ứng dụng web | Game theo lượt | **Game co-op real-time** |
|---|---|---|---|
| Ảnh ví dụ | Cửa sổ trình duyệt với form | Bàn cờ | **Ảnh chụp Panic Kitchen (bạn chèn)** |
| Sơ đồ mạng | Trình duyệt → yêu cầu → Server → phản hồi | A ↔ Server ↔ B | **Host ở giữa nối 3 máy, ~30 lần/giây** |
| Ghi chú | Gửi yêu cầu, hiện màn hình chờ; nhận phản hồi thì làm tiếp | Chờ nhận xong rồi mới đi tiếp | **Gói tin gửi và nhận liên tục để đồng bộ trạng thái giữa nhiều máy** |

**Dải dưới**: *Tốc độ truyền tin phụ thuộc: kích thước gói · tốc độ và độ trễ mạng giữa các máy · mất gói.* → **Vậy làm thế nào để game co-op real-time chạy mượt?**

**Nói** (chỉ lần lượt từng thẻ từ trái sang phải): "Em so sánh ba kiểu ứng dụng qua cách giao tiếp mạng. Với **ứng dụng web** và **game theo lượt**, giao tiếp khá đơn giản: gửi yêu cầu, hiện một giao diện chờ, đến khi nhận được phản hồi thì làm tiếp. Thời gian chờ phụ thuộc vài yếu tố: **kích thước gói tin, tốc độ và độ trễ mạng giữa các máy, và việc gói có bị mất hay không**. Với **game co-op real-time** thì khác: gói tin được **gửi và nhận liên tục** để đồng bộ trạng thái giữa nhiều máy, người chơi không thể ngồi nhìn màn hình chờ. **Vậy làm thế nào để một game co-op real-time chạy mượt?** Cơ chế nhóm em dùng để đồng bộ trạng thái sẽ ở slide tiếp theo."

*(Cần làm: chèn ảnh chụp gameplay vào khung thứ ba. Dừng một nhịp sau câu hỏi rồi mới chuyển slide.)*

---

## Slide 6 — Năm nguyên tắc để co-op real-time chạy mượt (1:15)
**Tiêu đề (có ghi chương)**: "Chương 2 · Muốn co-op real-time chạy mượt, cần năm nguyên tắc"
**Hình**: bảng 2 cột nối bằng mũi tên: **vấn đề** → **nguyên tắc** kèm một câu giải thích. Chưa nêu tên công cụ nào.

| # | Vấn đề | → Nguyên tắc |
|---|---|---|
| 1 | Các máy ở mạng khác nhau, sau NAT và tường lửa | **Kết nối được với nhau**: có điểm trung gian để các máy nối được, không cần cấu hình mạng |
| 2 | Gói tin lớn, gửi dồn dập | **Gửi ít, gửi gọn**: chỉ gửi phần thay đổi, đúng lúc cần; không gửi lại những gì máy kia đã biết |
| 3 | Mạng chậm, trễ giữa các máy | **Không bắt người chơi chờ**: phản hồi ngay trên máy mình; các máy khác làm mượt phần thấy được |
| 4 | Gói đến trễ, mỗi máy nhận một lúc | **Tính theo thời gian chung**: gửi mốc thời gian thay vì từng bước; gói đến sớm hay trễ đều ra cùng kết quả |
| 5 | Nhiều máy cùng sửa một thứ | **Một nguồn sự thật**: chỉ một máy chốt trạng thái chung; các máy khác gửi yêu cầu và nhận kết quả |

**Nói** (chỉ từng hàng, từ trên xuống): "Quay lại câu hỏi: làm thế nào để game co-op real-time chạy mượt? Em rút ra năm nguyên tắc. **Một**, trước hết các máy phải kết nối được với nhau: người chơi ở các mạng khác nhau, sau NAT và tường lửa, nên cần một điểm trung gian để nối mà không bắt người chơi cấu hình mạng. **Hai**, gói tin lớn và gửi dồn dập: gửi ít, gửi gọn, chỉ gửi phần thay đổi và đúng lúc cần. **Ba**, mạng chậm, trễ giữa các máy: không bắt người chơi chờ; phản hồi ngay trên máy mình, các máy khác làm mượt phần thấy được. **Bốn**, gói đến trễ, mỗi máy nhận một lúc: tính theo thời gian chung, gửi mốc thời gian thay vì từng bước, để gói đến sớm hay trễ đều ra cùng kết quả. **Năm**, nhiều máy cùng sửa một thứ sẽ bị lệch: cần một nguồn sự thật, chỉ một máy chốt trạng thái chung, các máy khác gửi yêu cầu và nhận kết quả. Đây là các nguyên tắc chung. **Vậy nhóm em dùng công cụ nào để áp dụng chúng?** Mời thầy cô xem slide tiếp theo."

*(Slide này chỉ nói nguyên tắc, không nhắc tên công cụ. Nguyên tắc 4 đã đổi từ "chịu gói mất" sang "tính theo thời gian chung", vì kênh truyền của NGO mặc định đã đảm bảo gói không mất; điều còn lại cần xử lý là gói đến trễ và đến không đồng thời.)*

---

## Slide 7 — Công cụ để áp dụng các nguyên tắc (kiến trúc lần 1) (1:10)
**Tiêu đề (có ghi chương)**: "Chương 2 · Công cụ để áp dụng các nguyên tắc"
**Hình**:
- Thanh trên: **Netcode for GameObjects 2.4.4 · Unity 6 (URP) · Unity Transport, nhịp đồng bộ 30 lần/giây**.
- 5 thẻ, mỗi thẻ ghép **nguyên tắc → công cụ** (đánh số khớp slide 6):

| # | Nguyên tắc | Công cụ | Làm gì |
|---|---|---|---|
| 1 | Kết nối được với nhau | **Unity Relay** | Chuyển tiếp lưu lượng, xuyên NAT, không cần mở cổng; mã hóa DTLS |
| 2 | Gửi ít, gửi gọn | **NetworkVariable** | Chỉ gửi khi giá trị đổi; yêu cầu di chuyển chỉ gửi khi đổi hướng |
| 3 | Không bắt người chơi chờ | **NetworkTransform** | Nhân vật chạy ngay trên máy mình, máy khác nội suy cho mượt |
| 4 | Tính theo thời gian chung | **ServerTime** | Gửi mốc thời gian của Host; mỗi máy tự tính tiến độ |
| 5 | Một nguồn sự thật | **ServerRpc · ClientRpc** | Client gửi yêu cầu lên Host; Host chốt rồi báo xuống mọi máy |

- Dải dưới "Mô hình Host – Client": Client A, B, C ↔ Unity Relay ↔ Host (cũng là người chơi, giữ trạng thái chuẩn của ván).

**Nói**: "Để áp dụng năm nguyên tắc, nhóm em dùng Netcode for GameObjects 2.4.4 trên Unity 6, chạy trên Unity Transport với nhịp đồng bộ 30 lần mỗi giây. Mỗi nguyên tắc có một công cụ tương ứng. **Kết nối được với nhau**: Unity Relay chuyển tiếp lưu lượng, xuyên NAT, người chơi không cần mở cổng mạng, dữ liệu mã hóa DTLS. **Gửi ít, gửi gọn**: NetworkVariable, chỉ gửi khi giá trị đổi; riêng yêu cầu di chuyển chỉ gửi khi người chơi đổi hướng. **Không bắt người chơi chờ**: NetworkTransform, nhân vật chạy ngay trên máy mình, các máy khác nội suy cho mượt. **Tính theo thời gian chung**: ServerTime, tức giờ của Host; với thứ chạy theo thời gian như thanh nấu, mỗi máy tự tính. **Một nguồn sự thật**: ServerRpc và ClientRpc, client gửi yêu cầu lên Host, Host chốt rồi báo xuống mọi máy. Về mô hình: ba Client và một Host, Host cũng là một người chơi và giữ trạng thái chuẩn của ván. Từ slide sau, em sẽ cho thấy các công cụ này hoạt động trong từng tình huống cụ thể."
**👉 Hết slide 7 là CHUYỂN NGAY sang slide 8 (phần bắt buộc bên dưới, đừng bỏ).**
*(Mức nội suy của NetworkTransform chưa kiểm trên prefab, nên chỉ nói "nội suy", không nêu con số.)*

**Đối chiếu code**: hàng 2 khớp `SubmitMovementServerRpc` chỉ gửi khi đổi hướng và NetworkVariable/NetworkList; hàng 4 khớp `ProgressNet` neo `NetworkManager.ServerTime`; hàng 5 khớp `RequestPickDropServerRpc`/`RequestInteractServerRpc`.

---

## 🔴 Slide 8 — Vì sao chọn NGO và Host-Authoritative? (1:20) ⚠️ PHẦN BẮT BUỘC NÓI, ĐỪNG BỎ
> 🔴🔴🔴 **ĐÂY LÀ PHẦN NÓI TIẾP CỦA SLIDE 7.** Hội đồng IT chắc chắn muốn nghe vì sao không dùng Socket, Mirror, Photon và vì sao chọn mô hình Host. Nói ngay sau khi giới thiệu công cụ ở slide 7, trước khi vào tình huống cụ thể ở slide 9.

**Tiêu đề (có ghi chương)**: "Chương 2 · Vì sao chọn NGO và Host-Authoritative?"
**Hình**: 2 bảng, cột được chọn tô xanh; dải dưới "Chọn: …".

**A. Chọn thư viện mạng** (Bảng 1.3 trong báo cáo)

| | Socket thuần | Mirror | Photon Fusion | **NGO** |
|---|---|---|---|---|
| Mức sẵn sàng | Rất thấp: tự xây giao thức | Rất cao | Cao | **Cao: có sẵn đồng bộ thực thể, biến, RPC** |
| Hạ tầng kết nối | Tự cấu hình vượt NAT | Tự cấu hình vượt NAT | Phụ thuộc đám mây Photon | **Liền mạch với Unity Relay** |
| Tương thích Unity | Độc lập Engine | Tốt | Tốt, lõi mạng thuộc Photon | **Tốt nhất: do Unity phát triển** |

**B. Chọn mô hình điều phối** (Bảng 1.4 trong báo cáo)

| | Client-Authoritative | Dedicated Server | **Host-Authoritative** |
|---|---|---|---|
| Nguồn chân lý duy nhất | Không có, dễ lệch trạng thái | Có | **Có: Host** |
| Xử lý tranh chấp vật phẩm | Khó | Tốt | **Tốt** |
| Chi phí hạ tầng | Thấp | Cao | **Không phát sinh** |

**Nói**:
"Trước khi đi vào từng tình huống, em xin nói vì sao nhóm chọn các công cụ này. Có hai lựa chọn: thư viện mạng, và mô hình điều phối.

**Về thư viện mạng.** Nhóm em đã cân nhắc ba hướng khác.
- ***Socket thuần***: linh hoạt nhưng phải tự xây giao thức, tự đồng bộ, tự vượt NAT. Nhóm muốn tập trung vào bài toán *tương tác bếp và xử lý tranh chấp*, chứ không phải tầng truyền tải thấp.
- ***Mirror***: mạnh và có nhiều kỹ thuật nâng cao, nhưng *phải tự cài thêm dịch vụ chuyển tiếp* để người chơi khác mạng kết nối được.
- ***Photon Fusion***: tốt, nhưng *phụ thuộc đám mây thương mại của bên thứ ba* và có giới hạn kết nối ở gói miễn phí.
- ***NGO***: *do chính Unity phát triển*, làm việc trực tiếp trên GameObject và Prefab của Unity 6, có sẵn đồng bộ thực thể, biến và RPC, và *kết hợp nguyên bản với Unity Relay* nên xuyên được NAT và tường lửa mà *không cần cấu hình NAT và không phát sinh chi phí máy chủ*.

**Về mô hình điều phối.** Có ba cách.
- ***Client-Authoritative***: mỗi máy tự quyết định trạng thái của mình. Rẻ, nhưng *không có nguồn chân lý*: dễ lệch, và rất khó xử lý khi hai người cùng lấy một vật phẩm.
- ***Dedicated Server***: một máy chủ riêng chạy toàn bộ logic. Chuẩn nhất, nhưng *chi phí hạ tầng cao*.
- ***Host-Authoritative***: một người chơi vừa chơi vừa làm máy chủ. Host là *nguồn chân lý duy nhất*, phân xử quyền sở hữu vật phẩm và giải quyết tranh chấp khi nhiều người tương tác cùng lúc, *không tốn máy chủ chuyên dụng*, phù hợp quy mô một đến bốn người, và kết hợp trực tiếp với NGO và Relay.

Vì vậy nhóm chọn **NGO kết hợp mô hình Host-Authoritative**. Giờ em xin cho thấy chúng hoạt động thế nào trong từng tình huống cụ thể."

**🔸 CHECKLIST Ý KHÔNG ĐƯỢC BỎ khi nói slide 8** (tick khi tập):
- [ ] Nêu 3 phương án khác: Socket thuần, Mirror, Photon Fusion
- [ ] Lý do bỏ từng cái: Socket (tự xây hết), Mirror (tự cài dịch vụ chuyển tiếp để vượt NAT), Photon (phụ thuộc đám mây bên thứ ba, giới hạn miễn phí)
- [ ] Lý do chọn NGO: Unity chính thức; liền mạch với Unity Relay, không cần cấu hình NAT; có sẵn đồng bộ thực thể, biến, RPC; tích hợp tốt Unity 6
- [ ] Lý do chọn Host-Authoritative: nguồn chân lý duy nhất, xử lý tranh chấp vật phẩm, không tốn máy chủ, hợp 1–4 người, kết hợp trực tiếp NGO và Relay
- [ ] Nói rõ vì sao không Client-Authoritative (dễ lệch) và không Dedicated Server (chi phí cao)

**Nếu bị hỏi vặn**: điểm yếu của Host-Authoritative là *ván phụ thuộc máy Host* (Host rời thì ván dừng) và Host có chút lợi thế độ trễ. Trả lời: nhóm chấp nhận đánh đổi vì quy mô nhỏ và không phát sinh chi phí máy chủ; hướng phát triển là Dedicated Server hoặc chọn Host mới (xem Q&A cuối).
*(Nguồn: Bảng 1.3 và 1.4 trong báo cáo, mục 1.2.)*

---

## Slide 9 — 🔍 CASE 1/5: Input và hành động (1:35)
> 🎬 **CLIP LÚC ĐANG LÀM (ô viền cam, bên phải GIF)**: *quay lúc nhóm làm phần nhặt đồ trên hai máy*: **08/09** "2 player nhặt item" · **16/09** "client tương tác với plate" · **18/09** "chạy được logic Plate trên Client". **Cách nói khi bật**: *"Đây là lúc nhóm em đang làm phần nhặt đồ. Lúc đầu client tương tác với vật bị lệch so với Host, nhóm em phải sửa nhiều vòng trước khi ra được kết quả như GIF bên cạnh."*
> 🏷️ **Slide 9–13 là 5 case áp dụng NGO trong gameplay.** Trên đầu mỗi slide có nhãn "CHƯƠNG 2 · 5 CASE ÁP DỤNG NGO" và thanh liệt kê *1 Input · 2 Di chuyển · 3 Trạng thái chung · 4 Tiến độ · 5 Sự kiện, vòng đời, vào ván*, case đang nói được tô đỏ. Khi vào slide 9, nói: *"Sau đây em xin trình bày 5 case áp dụng Netcode trong gameplay."*

**Tiêu đề**: "Case 1 · Input: người chơi A bấm nút, máy B biết bằng cách nào?"
**GIF**: 8–10 giây cắt từ game: A nhặt một nguyên liệu, B thấy nguyên liệu biến mất khỏi bàn và hiện trên tay A (quay đồng thời 2 màn hình cạnh nhau).

**① Tình huống / ② Câu hỏi** *(3 gạch ngắn)*:
- Máy B làm sao biết A vừa bấm nút?
- Máy nào quyết định hành động đó có hợp lệ?
- Nếu máy A tự đổi trạng thái mà máy B không biết thì sao?

**③ Hướng đã cân nhắc** *(2 dòng, gạch bỏ phương án trượt)*:
- ~~Máy A tự xử lý rồi báo cho các máy~~ → mỗi máy có thể thấy một phiên bản khác nhau, dễ lệch.
- ✅ **Mọi hành động đổi trạng thái chung phải do Host chốt.**

**④ Luồng giải pháp** *(chuỗi 5 ô mũi tên)*:
**Client bấm nút → gửi yêu cầu lên Host → Host kiểm tra → Host xử lý → đồng bộ kết quả xuống mọi máy.**

**⑤ Cơ chế NGO dùng**: **ServerRpc** (Client → Host) cho yêu cầu `RequestPickDrop`, `RequestInteract`, `RequestThrow`; kết quả đi xuống bằng **NetworkVariable** (vật đang ở tay ai).
**Chi tiết đáng nói** *(1 dòng nhỏ)*: Client chỉ gửi "tôi vừa bấm", **không** gửi "tôi nhặt vật này". Host tự xác định vật đang đứng gần dựa trên vị trí đã đồng bộ và bỏ yêu cầu nếu vật đã bị người khác nhặt trong cùng tick, nên Client không thể tự khai.

**Nói**: "Đặt vấn đề: A bấm nút nhặt trên máy của mình. Có ba câu hỏi: máy B làm sao biết, máy nào quyết định hợp lệ, và nếu A tự đổi mà B không biết thì sao? Nếu để A tự xử lý thì mỗi máy có thể thấy một căn bếp khác nhau. Vì vậy nhóm em để Host chốt mọi hành động đổi trạng thái chung. Luồng đi như sau: ... Để làm được, NGO cung cấp ServerRpc, một lời gọi hàm từ Client lên Host. Host kiểm tra luật, cập nhật biến mạng, và cả ba máy cùng thấy kết quả. Hệ quả: hai người cùng nhặt một vật thì Host nhận lần lượt, chỉ một yêu cầu thành công."

## Slide 10 — 🔍 CASE 2/5: Di chuyển (1:00)
> 🎬 **CLIP LÚC ĐANG LÀM (ô viền cam, trên cùng bên phải)**: **09/11** "NetworkTransform gây giật cục khi đang cầm đồ" và "đồng bộ playerMover cho client". **Cách nói**: *"Đây là lỗi nhóm em gặp thật: nhân vật cầm đồ bị giật vì NetworkTransform; đây là lý do em nói chờ Host là giật."*
**Tiêu đề**: "Case 2 · Di chuyển: không chờ Host, vì chờ là giật"
**Hình**: 2 cột so sánh với đồng hồ độ trễ nhỏ:

| Hành động nhặt/thả/thái | Di chuyển nhân vật |
|---|---|
| Ảnh hưởng người khác → **chờ Host chốt** (chậm 1 vòng mạng cũng được) | Chỉ ảnh hưởng chính mình → **máy chủ nhân vật tự chạy ngay** |

**Câu hỏi**: Nếu chờ Host chốt từng bước đi thì sao? → Nhân vật giật theo độ trễ mạng của người chơi.

**Giải pháp**: Máy sở hữu chạy `PlayerMover` ngay lập tức. Các máy khác nhận vị trí qua **NetworkTransform** (owner-authority), có **nội suy** để chuyển động mượt và **ngưỡng gửi 0,001**: nhân vật đứng yên thì không gửi gói tin nào. Host chỉ nhận hướng đi khi nó *đổi* (`SubmitMovementServerRpc`) để đồng bộ animation và ngắt tương tác. **Animation không dùng NetworkAnimator**: Host đồng bộ tốc độ bằng biến nhẹ, mỗi máy tự điều khiển Animator.

**Nói**: "Có một ngoại lệ có chủ ý. Di chuyển chỉ ảnh hưởng chính người chơi, nên em để máy của họ tự chạy ngay, không chờ Host. Nếu chờ thì nhân vật sẽ giật theo độ trễ. Các máy khác nhận vị trí và nội suy cho mượt. Nguyên tắc nhóm em dùng: *cái gì ảnh hưởng người khác thì Host quyết; cái gì chỉ ảnh hưởng mình thì chạy cục bộ cho mượt.*"

## Slide 11 — CASE 3/5: Trạng thái chung (55s)
> 🎬 **CLIP LÚC ĐANG LÀM (ô viền cam, cuối cột trái)**: **30/10** "Client không load được NetworkObject" · **20/11** "loading gameplay chỉ tắt khi tải đủ". **Cách nói**: *"Đây là lỗi máy vào sau thấy thiếu đối tượng; từ đó nhóm em thiết kế để máy vào sau nhận ngay trạng thái hiện tại."*
**Tiêu đề**: "Case 3 · Trạng thái chung: máy C tải xong, thấy đủ nồi, đơn, điểm" *(câu hỏi dài "cái nồi đang có hai nguyên liệu, danh sách đơn còn ba; máy C vừa tải xong thì thấy gì?" dùng làm lời mở khi nói)*
**① Tình huống**: máy C tải scene chậm hơn; khi vào thì ván đã có đơn hàng, nồi đã có nguyên liệu, điểm đã khác 0.
**② Câu hỏi**: Làm sao C thấy đủ trạng thái hiện tại mà không cần ai gửi lại từ đầu? Làm sao tiết kiệm băng thông khi 99% thời gian trạng thái không đổi?

**③–④ Giải pháp**: tách rõ **trạng thái** (có thể đọc lại bất cứ lúc nào) khỏi **sự kiện** (xảy ra một lần).
- Trạng thái → **NetworkVariable / NetworkList**: Host ghi, **chỉ gửi khi giá trị đổi**; máy mới vào nhận giá trị hiện tại. Ví dụ: điểm (`NetworkVariable<int>`), danh sách đơn (`NetworkList`), nguyên liệu trên đĩa (`NetworkList`).
- Máy nào cũng **tự dựng hình món ăn** từ danh sách đó (hình chỉ là hiển thị cục bộ), không truyền hình ảnh qua mạng.

**⑤ Kết quả**: đơn hàng, điểm, đĩa, nồi giống nhau trên mọi máy; phần dữ liệu truyền chỉ là *thay đổi*.

**Nói**: "Nhóm em phân biệt hai loại thông tin. Thứ gì là trạng thái, như điểm, đơn hàng, nguyên liệu trong nồi, thì lưu vào biến đồng bộ: chỉ gửi khi đổi, và máy vào sau vẫn đọc được giá trị hiện tại. Máy nào cũng tự dựng hình món ăn từ danh sách đó, không gửi hình."

## Slide 12 — 🔍 CASE 4/5: Tiến độ theo thời gian (1:15)
> 🎬 **CLIP LÚC ĐANG LÀM (ô viền cam, bên phải GIF)**: **25/09** "thanh tiến độ nồi (Pot CookProgressUI)" · **03/10** "Pot v3". **Cách nói**: *"Bản đầu của thanh nấu, trước khi nhóm em chuyển sang cách gửi mốc thời gian."* ⚠️ Chỉ nói câu "trước khi chuyển sang" nếu bạn nhớ đúng là bản đầu từng làm cách khác; nếu không thì chỉ nói "bản đầu tiên".
**Tiêu đề**: "Case 4 · Tiến độ: thanh nấu chạy cùng nhịp, không gửi % qua mạng" *(ý "không ai gửi 10%, 11%, 12%… qua mạng" nói thành lời)*
**GIF**: 8 giây: nồi đang nấu, ba màn hình cạnh nhau, thanh tiến độ chạy cùng nhịp, kết thúc bằng "chín" rồi chuyển "cảnh báo cháy".

**① Tình huống**: món cần 20 giây để chín.
**② Câu hỏi**: làm sao ba máy hiển thị tiến độ cùng nhịp, mà không gửi dữ liệu mỗi frame?

**③ Hướng cân nhắc**:
- ❌ Host gửi % mỗi frame → tốn băng thông, và vẫn giật khi gói tin trễ.
- ❌ Mỗi máy tự đếm giờ riêng → lệch, mỗi máy một đồng hồ.
- ✅ **Host chỉ gửi mốc bắt đầu và tổng thời gian; mỗi máy tự tính theo đồng hồ chung.**

**④ Cơ chế**: `ProgressNet { IsStarted, StartTime, TotalTime, Progress }` trong một **NetworkVariable**. Host chỉ ghi khi trạng thái đổi: đặt nồi lên bếp, nhấc ra, thêm nguyên liệu. Mỗi máy nội suy theo **ServerTime** của NGO:
**P(t) = P₀ + (ServerTime − StartTime) / TotalTime**

**Chi tiết**: thêm nguyên liệu giữa chừng → tiến độ giảm một nửa; để quá lửa → chín → cảnh báo → cháy. **Đồng hồ ván chơi** và **pause toàn mạng** cũng dùng cùng nguyên tắc.

**Nói**: "Thanh nấu là ví dụ tiêu biểu cho nguyên tắc: gửi công thức thay vì gửi kết quả. Host chỉ nói 'bắt đầu nấu lúc này, cần 20 giây', còn mỗi máy tự nhìn đồng hồ chung để vẽ thanh tiến độ. Đồng hồ chung do NGO cung cấp. Kết quả: ba máy cùng nhịp, mà đường truyền chỉ có một lần ghi mỗi khi người chơi tác động vào nồi."

## Slide 13 — 🔍 CASE 5/5: Sự kiện, vòng đời đối tượng và vào ván (1:35)
> 🎬 **HAI Ô CLIP LÚC ĐANG LÀM (viền cam, cuối cột giữa và cột phải)**: cột giữa: **10/09** "network pooling" (và "refactor hệ thống network pooling mới"); cột phải: **29/10** "luồng vào gameplay" và **19/11** "màn loading che map đến khi nhân vật spawn xong". **Cách nói cột phải**: *"Đây là lúc nhóm em làm luồng vào ván; mỗi lần thiếu một bước là có máy kẹt ở màn loading."*
**Tiêu đề**: "Case 5 · Sự kiện, vòng đời đối tượng và vào ván"
Slide này có 3 khối ngang, mỗi khối một câu hỏi.

### Khối A — "Giao món đúng": sự kiện xảy ra một lần (0:25)
- **Câu hỏi**: tiếng chuông, hiệu ứng, thông báo "giao đúng" cần phát ở mọi máy *một lần*. Có cần lưu vào trạng thái không?
- **Giải pháp**: **ClientRpc** (Host → mọi máy) cho sự kiện một lần: giao đúng, giao sai, hết hạn, tổng kết ván. Còn hiệu ứng suy ra từ trạng thái (tiếng dao, lửa bếp) thì mỗi máy tự kích hoạt khi **OnValueChanged**, không cần RPC riêng.
- **Nguyên tắc**: *Không phải việc gì cũng cần RPC.*

### Khối B — Vòng đời đối tượng (0:25)
- **Câu hỏi**: nguyên liệu và đĩa liên tục sinh ra, biến mất. Tạo và hủy liên tục có ổn không?
- **Giải pháp**: **Host là bên duy nhất sinh/hủy** đối tượng mạng. **Custom Network Object Pool** tái sử dụng: `Spawn()` vào mạng và `Despawn(false)` gỡ khỏi mạng nhưng giữ lại bộ nhớ. Đồ đang cầm được **gắn vào nhân vật (parenting)** để mọi máy thấy đúng vị trí, và quyền sở hữu mạng của vật vẫn thuộc Host.

### Khối C — 🔍 Vào ván: để cả ba máy bắt đầu cùng lúc (0:45)
- **Tình huống**: máy A tải scene xong sau 2 giây, máy C sau 9 giây. Nếu Host sinh đối tượng quá sớm?
- **Hậu quả**: máy chậm nhận đối tượng khi nó vẫn đang ở scene cũ → lỗi, lệch trạng thái.
- **Giải pháp (bắt tay 3 bước)**: ① Host gửi **GameSessionSnapshot** (danh sách người chơi, màn chơi), mọi máy **ACK**, quá 10s thì **hủy phiên** · ② Tải scene đồng loạt, Host **chỉ sinh đối tượng sau khi mọi máy tải xong** · ③ **Loading barrier**: mọi máy xác nhận đã nhận đủ đối tượng rồi mới hiện màn chơi.
- **Khi có người rớt mạng**: thu hồi nhân vật, cập nhật danh sách; Host rớt thì các máy về menu an toàn. **Pause** do một NetworkVariable điều khiển nên mọi máy dừng cùng lúc.

**Nói**: "Ba mảnh ghép cuối của phần đồng bộ. Một: sự kiện chỉ xảy ra một lần thì dùng ClientRpc; hiệu ứng suy ra từ trạng thái thì máy nào tự làm. Hai: đối tượng chỉ do Host sinh và hủy, dùng pool để không cấp phát liên tục. Ba, và là phần nhóm em đầu tư nhiều: các máy tải scene nhanh chậm khác nhau, nên nhóm em dùng giao thức bắt tay có xác nhận, và chỉ cho hiện màn chơi khi tất cả đã sẵn sàng."

> 🔴🔴 **CÂU CHỐT CUỐI SLIDE 13 (chuyển sang Chương 3), đừng bỏ:**
> *"Đồng bộ trong một phiên đã giải xong. Nhưng người chơi tìm thấy nhau như thế nào? Sau đây em xin phép trình bày **Chương 3: Hệ sinh thái**, gồm tài khoản, bạn bè, phòng chờ và backend."*
> *(Dừng một nhịp, rồi mới chuyển sang slide 14.)*

---

# CHƯƠNG 3 — HỆ SINH THÁI
> Từ slide 15 là scene **Main Menu**, kể theo **trình tự người chơi dùng game**: Đăng nhập → Bạn bè → Lobby → Vào ván. Mỗi slide có khung ảnh chụp màn hình (chấm nét đứt) và **📸 checklist ảnh** để bạn chụp bổ sung; dải chip ở đáy slide liệt kê các tính năng cùng nhóm.

## Slide 14 — CHƯƠNG 3: Hệ sinh thái, bản đồ hệ thống (50s)
**Tiêu đề (có ghi chương)**: "Chương 3 · Hệ sinh thái: người chơi tìm thấy nhau thế nào?"
**Câu nói (lớn, ở giữa)**: *"Làm thế nào để rất nhiều người, ở những thiết bị khác nhau, cùng cài một game, có thể tìm thấy nhau và cùng vào một phiên chơi?"*

**Bảng bài toán → hệ thống** (dưới câu hỏi):

| Câu hỏi | Hệ thống giải | Ai cung cấp |
|---|---|---|
| Ai đang tham gia game? | **Account / Authentication** | Backend riêng của nhóm |
| Người chơi tìm thấy nhau thế nào? | **Friends + trạng thái online** | Backend (SignalR) |
| Ai chơi cùng ai? | **Lobby / Room** | Backend riêng (không dùng Unity Lobbies) |
| Hai mạng khác nhau nối thế nào? | **Relay** | Unity Relay (chỉ chuyển tiếp mạng) |
| Dữ liệu người chơi lưu ở đâu? | **Backend + Database** | ASP.NET Core + PostgreSQL |

**Dòng chú thích**: *Mỗi dịch vụ một vai trò. Unity Relay không quản lý tài khoản hay lobby; Unity Authentication (ẩn danh) chỉ dùng để cấp quyền cho Relay.*

**Nói**: "Đến đây phần chơi đã chạy. Nhưng nó mới giải quyết một phần. Phần lớn người dùng sẽ hỏi: làm sao tìm bạn, làm sao vào chung phòng? Nhóm em chia bài toán này thành 5 câu hỏi, mỗi câu có một hệ thống đảm nhiệm. Em xin nhấn mạnh nhóm em phân biệt rõ vai trò: Relay chỉ chuyển tiếp lưu lượng mạng, còn tài khoản, bạn bè và phòng chơi do backend riêng của nhóm xây."

## Slide 15 — MAIN MENU ① Đăng nhập và tài khoản (45s)
> 🎬 **Ảnh 1 có thể thay bằng CLIP lúc làm**: **05/10** "Login Google, đồng bộ tài khoản" · **02–04/11** "khôi phục tài khoản, khôi phục tài khoản không hoạt động".
> 🧭 **Slide 15–18 đi theo TRÌNH TỰ NGƯỜI CHƠI DÙNG GAME ở scene Main Menu**: ① Đăng nhập → ② Bạn bè → ③ Lobby → ④ Vào ván (Relay, backend). Trên đầu mỗi slide có thanh bước, bước đang nói được tô đỏ. Khi vào slide 15, nói: *"Em xin trình bày theo đúng trình tự một người chơi dùng game, bắt đầu từ màn đăng nhập."*

**Tiêu đề**: "Chương 3 · ① Hàng nghìn máy cùng game: làm sao biết ai là ai?"
**Hình (bên trái, 3 khung ảnh chụp màn hình bạn sẽ thay bằng ảnh thật)**:
- **ẢNH 1 · Màn đăng nhập**: email, mật khẩu, nút Google, liên kết Quên mật khẩu
- **ẢNH 2 · Đăng ký + OTP**: form đăng ký, ô nhập mã OTP qua email
- **ẢNH 3 · Hồ sơ cá nhân**: avatar, đổi mật khẩu, xóa tài khoản

**Bên phải (3 câu hỏi → giải pháp)**:
1. *Chứng minh mình là ai?* → Email hoặc Google OAuth (qua Firebase); quên mật khẩu: OTP gửi qua email.
2. *Không ai giả danh được?* → JWT Access + Refresh Token (xoay vòng); mọi request gắn Bearer, kênh SignalR cũng cần JWT.
3. *Danh tính đi vào ván thế nào?* → Host nhận tên, avatar, ID qua message mạng, gói thành snapshot để mọi máy thấy đúng người.

**Dải chip "Cùng nhóm chức năng đã làm"**: Đăng ký · Quên mật khẩu (OTP) · Đăng nhập Google · Tự đăng nhập lại · Hồ sơ và avatar · Đổi mật khẩu · Xóa tài khoản · Bảng xếp hạng.

**Nói**: "Bước đầu tiên khi mở game là đăng nhập. *(Chỉ ảnh 1.)* Đây là màn đăng nhập: email và mật khẩu, nút Google, và liên kết quên mật khẩu. Câu hỏi: **hàng nghìn máy cài cùng một game, làm sao biết ai là ai, và không ai giả danh người khác?** Nhóm em cho đăng nhập bằng email hoặc Google qua Firebase; quên mật khẩu thì gửi OTP qua email *(chỉ ảnh 2: đăng ký và nhập OTP)*. Sau khi đăng nhập, phiên làm việc dùng JWT gồm Access Token và Refresh Token xoay vòng; mọi yêu cầu gắn Bearer token và kênh SignalR cũng yêu cầu JWT hợp lệ. Danh tính còn đi vào ván: Host nhận tên, avatar và ID qua message mạng, gói thành snapshot để mọi máy hiển thị đúng người. *(Chỉ ảnh 3.)* Cùng nhóm chức năng này nhóm em đã làm: đăng ký, đăng nhập lại tự động, hồ sơ và avatar, đổi mật khẩu, xóa tài khoản, và bảng xếp hạng."

**📸 CHECKLIST ẢNH CHỤP cần có cho slide 15** (để khi nói tới tính năng nào cũng có hình):
- [ ] Màn đăng nhập (email, mật khẩu, nút Google, "Quên mật khẩu")
- [ ] Màn đăng ký
- [ ] Màn nhập OTP (đăng ký hoặc quên mật khẩu)
- [ ] Màn quên mật khẩu / đặt lại mật khẩu
- [ ] Hồ sơ cá nhân (avatar, tên) + đổi avatar
- [ ] Màn đổi mật khẩu, màn xóa tài khoản (gõ "DeleteAccount" xác nhận)
- [ ] Bảng xếp hạng
- [ ] (Tùy chọn) cảnh đăng nhập Google mở trình duyệt

> ⚠️ Nhớ đối chiếu trong game: OTP và Quên mật khẩu có đúng như đã mô tả (báo cáo ghi OTP qua SMTP; tài liệu Docs chưa liệt kê endpoint này).

---

## Slide 16 — MAIN MENU ② Bạn bè và thông báo (50s)
> 🎬 **Ảnh 1 có thể thay bằng CLIP lúc làm**: **30/10** "leaderboard mới + bạn bè" · **06/12** "đồng bộ trạng thái bạn bè theo phản hồi server, resync khi reconnect".
**Tiêu đề**: "Chương 3 · Main Menu ② Bạn bè: tìm nhau, biết nhau online"
**Hình (bên trái, 3 khung ảnh)**:
- **ẢNH 1 · Danh sách bạn**: 3 tab (Bạn bè, Lời mời, Thêm bạn), chấm online, chấm đỏ bạn mới
- **ẢNH 2 · Toast thông báo**: lời mời kết bạn hoặc bạn mới vừa chấp nhận
- **ẢNH 3 · Thao tác với bạn**: xem hồ sơ, mời vào phòng, hủy kết bạn

**Bên phải (3 câu hỏi → giải pháp)**:
1. *Bạn mình đang online không?* → SignalR (`PresenceHub`) đẩy trạng thái online tức thời, không để client hỏi liên tục.
2. *Lời mời đến ngay khi gửi?* → Server đẩy lời mời kết bạn và thông báo khi được chấp nhận; client hiện Toast và chấm đỏ.
3. *Mất kết nối thì sao?* → Client tự nối lại sau 10 giây và lấy các lời mời, bạn mới bị lỡ khi offline.

**Dải chip**: Thêm bạn · Chấp nhận / Từ chối · Hủy kết bạn · Xem hồ sơ bạn · Toast thông báo · Chấm đỏ bạn mới · Mời vào phòng (chờ 15 giây).

**Nói**: "Bước thứ hai là bạn bè. *(Chỉ ảnh 1.)* Màn hình bạn bè có ba tab: danh sách bạn, lời mời, và thêm bạn. Câu hỏi: bạn mình đang online không, lời mời có đến ngay khi gửi không, và mất kết nối thì sao? Nhóm em dùng SignalR, kênh PresenceHub: server đẩy trạng thái online và lời mời kết bạn tức thời, client không phải hỏi liên tục. Khi có lời mời hoặc bạn mới chấp nhận, game hiện thông báo dạng Toast *(chỉ ảnh 2)* và chấm đỏ trên nút bạn bè. Nếu mất kết nối, client tự nối lại sau 10 giây và lấy các lời mời, bạn mới bị lỡ. *(Chỉ ảnh 3.)* Cùng nhóm chức năng này: thêm bạn, chấp nhận hoặc từ chối, hủy kết bạn, xem hồ sơ bạn, và mời bạn vào phòng, có thời gian chờ 15 giây giữa các lần mời."

**📸 CHECKLIST ẢNH CHỤP cần có cho slide 16**:
- [ ] Danh sách bạn có chấm online (tab Bạn bè)
- [ ] Tab Lời mời (đang có lời mời đến, nút Chấp nhận / Từ chối)
- [ ] Tab Thêm bạn (tìm theo tên)
- [ ] **Toast thông báo** (lời mời mới, hoặc bạn mới vừa chấp nhận)
- [ ] Chấm đỏ / badge trên nút Friend
- [ ] Menu thao tác với một bạn: Xem hồ sơ, Mời vào phòng, Hủy kết bạn
- [ ] Hồ sơ của người khác (xem trang cá nhân bạn)

---

## Slide 17 — MAIN MENU ③ Lobby (1:10)
> 🎬 **Ảnh 1 có thể thay bằng CLIP lúc làm**: **27/09** "Mainmenu + Lobby + Setting" · **22/10** "Kick out Lobby, player Ready" · **07–08/11** "UI/UX lobby" · **15/11** "hiệu ứng ở menu + lobby".
**Tiêu đề**: "Chương 3 · Main Menu ③ Lobby: phòng chờ, mời bạn, chọn màn"
**Hình (bên trái, 3 khung ảnh)**:
- **ẢNH 1 · Phòng chờ**: 3–4 người chơi (avatar, nhân vật 3D, nút Ready, mã phòng 6 số)
- **ẢNH 2 · Chọn màn**: danh sách màn theo chapter, số sao, màn bị khóa
- **ẢNH 3 · Mời / xin vào / Kick**: lời mời, xin vào phòng chờ Host duyệt, nút Kick

**Bên phải (3 câu hỏi → giải pháp)**:
1. *Ai được vào phòng?* → Nhập mã 6 số, được bạn mời, hoặc xin vào và Host duyệt. Host có thể Kick.
2. *Phòng tồn tại thế nào?* → Backend quản lý: `Pending → Playing →` mở lại `Pending` sau ván. Heartbeat dọn phòng ảo khi Host rớt.
3. *Màn chơi đến từ đâu?* → Level đọc từ dữ liệu (`LevelDatabase`), mở khóa theo số sao; server giữ catalog để tính sao.

**Dải chip**: Tạo phòng · Mã 6 số · Invite bạn · Xin vào, Host duyệt · Kick · Ready · Chọn nhân vật · Chọn màn (đọc từ data) · Tối đa 4 người.

**Nói**: "Bước thứ ba là Lobby, tức phòng chờ. *(Chỉ ảnh 1.)* Host tạo phòng và nhận mã 6 số. Bạn bè vào được bằng cách nhập mã, được mời, hoặc xin vào rồi Host duyệt *(chỉ ảnh 3)*; Host có thể Kick người chơi. Mỗi người chọn nhân vật và bấm Ready. Host chọn màn chơi *(chỉ ảnh 2)*: danh sách màn đọc từ dữ liệu LevelDatabase, mở khóa theo số sao đã đạt. Về phía backend, lobby do backend của nhóm quản lý, với các trạng thái Pending, Playing, rồi mở lại Pending sau ván; Host gửi heartbeat để backend dọn những phòng ảo khi Host rớt đột ngột. Vì sao nhóm tự xây Lobby: để lobby gắn với tài khoản, bạn bè, lời mời và trạng thái ván trên cùng một hệ thống, còn Relay chỉ làm đường truyền. Và khi Host bấm Start, ta sang bước cuối: hai mạng nối nhau thế nào."

**📸 CHECKLIST ẢNH CHỤP cần có cho slide 17**:
- [ ] Màn Main Menu có nút tạo phòng / nhập mã
- [ ] Nhập mã phòng 6 số (Join Lobby)
- [ ] Phòng chờ đủ 3–4 người: avatar, nhân vật 3D, trạng thái Ready, mã phòng
- [ ] **Chọn nhân vật** (prev / next)
- [ ] **Chọn màn** (Select level): chapter, sao, màn khóa. Nhắc ý "đọc từ data"
- [ ] **Lời mời vào phòng** (invite, nút Accept / Reject có thanh đếm)
- [ ] **Xin vào phòng** và hộp thoại Host duyệt
- [ ] **Kick** (menu trên một người trong phòng) và thông báo cho người bị kick
- [ ] Nút Start của Host

---

## Slide 18 — MAIN MENU ④ Vào ván: Relay và Backend (40s)
**Tiêu đề**: "Chương 3 · ④ Relay và Backend: hai mạng nối nhau thế nào?"
*(Bước cuối của trình tự dùng Main Menu: khi Host bấm Start. Dữ liệu người chơi nằm ở đâu thì nói ở cột phải.)*
**Hình trái**: sơ đồ 4 bước Relay:
1. Host: tạo **Relay allocation**, nhận **Join Code**.
2. Host gửi Join Code + yêu cầu tạo phòng lên backend; backend trả **mã phòng 6 số** (hai mã này khác nhau).
3. Client nhập mã phòng; backend trả Join Code; Client `JoinAllocation`, `StartClient`.
4. NGO bắt đầu đồng bộ qua Relay (DTLS).

**Hình phải**: Backend: **ASP.NET Core 9 (Clean Architecture 4 tầng) · EF Core · PostgreSQL 15 · Docker Compose**.
- **Kết quả ván do server tính**: client gửi kết quả, server **tự tính sao** theo catalog level, **chống ghi trùng bằng `ResultId`**, level lạ bị từ chối.
- Bảng xếp hạng, hồ sơ, avatar (Cloudinary).

**Nói**: "Relay giải một bài toán rất cụ thể: hai máy sau tường lửa, không mở cổng, vẫn nối được. Host nhận một mã Relay, gửi lên backend; client xin mã đó qua backend rồi nối vào. Backend còn lưu hồ sơ và kết quả. Kết quả ván do server tự tính, nên client không thể tự khai điểm."

---

# CHƯƠNG 4 — TỔNG KẾT

## Slide 19 — CHƯƠNG 4 Tổng kết: hệ thống logic đồ sộ (kiến trúc lần 2) (1:30) ⭐
**Tiêu đề (có ghi chương)**: "Chương 4 · Tổng kết: hệ thống đồ sộ chạy phía sau một ván chơi"
> 🔴 **Thông điệp của slide này**: *một hệ thống logic đồ sộ mà nhóm đã tự xây dựng*, gồm nhiều lớp và nhiều hệ thống chạy cùng lúc, được tách bạch rõ ràng. Mở đầu bằng: *"Sang Chương 4, Tổng kết. Trên màn hình chỉ thấy nhân vật chạy nhảy, nhưng phía sau là cả một hệ thống logic đồ sộ mà nhóm đã xây dựng."*

**Hình chính**: sơ đồ phân lớp hoàn chỉnh (dựng từ slide 7, bổ sung):
```
┌────────────── Game Client (Unity) ──────────────┐
│ UI/Menu (View–Controller)                        │
│ Gameplay layer: trạm bếp, nguyên liệu, đơn, điểm │
│ Network layer: Network Adapter + NGO             │
└──────┬───────────────┬────────────────────┬──────┘
       REST           SignalR              NGO (UDP, DTLS)
       │               │                    │
  ┌────┴───────────────┴────┐          Unity Relay ── Host
  │ Backend: Account · Friends · Lobby · Game · Leaderboard │
  │ PostgreSQL · Docker                                      │
  └─────────────────────────┘
```

**Khung "Trong 1 giây chơi, bên dưới đang chạy:"** *(5–6 dòng ngắn dạng chấm tròn)*:
- 30 lần/giây NGO đồng bộ vị trí (chỉ khi có thay đổi)
- Đồng hồ ván chơi chung theo ServerTime
- Host sinh đơn hàng mới, kiểm tra giao món, cộng điểm
- Tiến trình nấu, thái, rửa chạy ở nhiều trạm cùng lúc
- Pool tái sử dụng đối tượng
- Heartbeat phòng, SignalR trạng thái bạn bè (ở ngoài trận)

**Khung "Tổ chức để mỗi thứ có chỗ của nó"** *(chỉ dùng bằng chứng thật)*:
- **14 assembly** với phụ thuộc một chiều (module hóa)
- Mỗi đối tượng gameplay = **thân cục bộ + Network Adapter** (tách logic khỏi lớp mạng)
- UI theo **View – Controller**; dữ liệu cấu hình trong **ScriptableObject**
- Backend **Clean Architecture** 4 tầng
- Công cụ dựng/kiểm tra layout level ngay trong Editor

**Nói**: "Để kết phần kỹ thuật, em xin nhìn lại toàn bộ. Trên màn hình, người chơi chỉ thấy nhân vật chạy và nấu. Nhưng trong mỗi giây, có rất nhiều hệ thống hoạt động cùng lúc. Nhóm em cố gắng phân tách rõ: lớp giao diện, lớp gameplay, lớp mạng, và backend; từng đối tượng game tách phần logic khỏi phần đồng bộ mạng; các luồng giao tiếp có đường riêng: REST cho dữ liệu cần tin cậy, SignalR cho sự kiện tức thời, NGO cho đồng bộ trận. Mục tiêu không chỉ là game chạy được, mà là một hệ thống có trách nhiệm rõ ràng, để sửa một phần không làm hỏng phần khác."

*(Tùy thời gian, có thể tách 2 slide: 19a sơ đồ phân lớp, 19b "dưới mui xe". Nếu tách thì bù bằng cách rút slide 14 và 18.)*

## Slide 20 — CHƯƠNG 4 Tổng kết: kết quả, giá trị và hướng phát triển (50s)
**Tiêu đề (có ghi chương)**: "Chương 4 · Tổng kết: kết quả, giá trị và hướng phát triển"
**Cột 1 — Kết quả đạt được**:
- Đồng bộ nhất quán 2–4 người chơi qua Internet thật, không cấu hình mạng
- Xử lý đúng các tình huống: thao tác đồng thời, người rớt kết nối, Host rời đi, vào ván không đồng đều
- Hệ thống tài khoản, bạn bè, lobby, bảng xếp hạng hoàn chỉnh, chạy bằng Docker
- Kiểm thử trên 3 máy thật, 3 mạng khác nhau

**Cột 2 — Giá trị**:
- Một ví dụ end-to-end về thiết kế đồng bộ cho game co-op real-time
- Kiến trúc tách lớp, có thể tái sử dụng cho game multiplayer khác

**Cột 3 — Hướng phát triển (chỉ 2 mục)**:
1. **Dedicated Server hoặc chọn Host mới** để ván không phụ thuộc máy Host
2. **Mở rộng quy mô phòng** vượt 4 người bằng tối ưu cấu trúc đồng bộ

---

# DEMO VÀ KẾT

## Slide 21 — Demo 3 máy thật (3:30) 🎥
**Slide hiển thị**: bảng 7 giai đoạn, mỗi dòng có cột "Chứng minh" và tích ✔ khi đã xong (để hội đồng theo dõi).

| # | Thao tác | Chứng minh | Gắn với slide |
|---|---|---|---|
| 1 | Máy A đăng nhập, tạo phòng | Account, tổ chức phiên | 15, 17 |
| 2 | Máy B, C tham gia (1 người bằng mã, 1 người qua lời mời bạn) | Nhiều client, SignalR, Relay | 16–18 |
| 3 | Cả ba vào gameplay | Đồng bộ trạng thái ban đầu, bắt tay, loading barrier | 13 |
| 4 | A di chuyển, B tương tác | Đồng bộ input và hành động | 9, 10 |
| 5 | B và C phối hợp nấu và giao một đơn | Đồng bộ progress, trạng thái chung | 11, 12 |
| 6 | Cả ba nhìn điểm số và đồng hồ | Đồng bộ trạng thái game | 11, 12 |
| 7 | Một máy thoát đột ngột | Xử lý disconnect | 13 |

**Mẹo dẫn**: trước khi chạy nói "mỗi bước em làm chứng minh cho một slide vừa nêu"; mỗi bước dẫn 1 câu, tránh im lặng. Giai đoạn 5 mời hội đồng nhìn **thanh nấu ở cả 3 màn hình cùng chạy**.
**Dự phòng**: video quay sẵn cùng kịch bản; quyết định trước "quá 30 giây lỗi thì chuyển video".

## Slide 22 — Cảm ơn (10s)
"Nhóm em xin chân thành cảm ơn cô Vân Anh, quý thầy cô và các bạn đã lắng nghe. Nhóm em sẵn sàng trả lời câu hỏi ạ."

---

## Chuẩn bị ảnh và video

| Cần | Dùng ở |
|---|---|
| **Video loop 10–15s**: cảnh 3 người cùng nấu, giao món | Slide 3 |
| 3–4 ảnh/clip chú thích trạm bếp (thớt, nồi, đĩa, bồn rửa, quầy giao) | Slide 4 |
| **GIF 8–10s ghép 2 màn hình**: A nhặt, B thấy ngay | Slide 9 |
| GIF ngắn: nhân vật chạy mượt ở máy remote | Slide 10 (tùy chọn) |
| **GIF 8s ghép 3 màn hình**: thanh nấu chạy cùng nhịp, chín rồi cảnh báo cháy | Slide 12 |
| Ảnh màn loading "chờ mọi máy" hoặc Waiting/Ready ở lobby | Slide 13 |
| Ảnh màn menu: đăng nhập, danh sách bạn, phòng chờ có 3 người | Slide 15–17 |
| Ảnh màn tổng kết với sao | Slide 4 hoặc 20 |

## 🟡 PHẦN ĐANG CÂN NHẮC — 3 slide ẩn (slide 23–25 trong PPTX)

Ba slide này đã có trong file PPTX nhưng **đang ẩn**, có nhãn "ĐANG CÂN NHẮC". Muốn dùng thì bỏ ẩn rồi kéo tới vị trí gợi ý. Mỗi slide thêm khoảng 45–60 giây, nên nếu dùng cả ba thì cần cắt bớt chỗ khác (xem cuối mục).

### Slide 23 — Công nghệ sử dụng (45s) · chèn sau slide 7, nếu muốn thêm phần backend
- **Hình**: 4 thẻ: Client · Kết nối · Backend · Dịch vụ ngoài; dải dưới "Vì sao NGO".
- **Nói**: "Em điểm nhanh công nghệ theo 4 nhóm. Client dùng Unity 6 với Netcode for GameObjects. Kết nối đi qua Unity Relay nên người chơi không cần mở cổng mạng. Backend là ASP.NET Core 9 với PostgreSQL, SignalR cho sự kiện tức thời, JWT cho phiên đăng nhập. Ngoài ra có Google OAuth, gửi OTP qua SMTP và Cloudinary. Nhóm chọn NGO vì tích hợp sẵn trong Unity, đi cùng Relay và đủ cho co-op 2–4 người. Em sẽ không đi sâu từng công nghệ, vì các slide sau sẽ gặp lại chúng trong từng bài toán."
- **Lưu ý**: slide 7 đã nói công nghệ mạng (NGO, Relay, DTLS, tick rate). Nếu dùng slide này thì chỉ nhấn vào backend (ASP.NET Core, PostgreSQL, SignalR, JWT, dịch vụ ngoài).

### Slide 24 — Phân tích: use case (50s) · chèn sau slide 4 (hoặc trước slide 14)
- **Hình**: 2 tác nhân (Người chơi, Người chơi làm Host) và 4 nhóm chức năng: Tài khoản · Xã hội và phòng · Chơi trong ván · Kết quả.
- **Nói**: "Về phân tích, hệ thống có hai vai trò: người chơi, và người chơi làm Host. Chức năng chia 4 nhóm: tài khoản, xã hội và phòng, chơi trong ván, và kết quả. Điểm khác so với game đơn: Host không phải máy chủ riêng mà là một người chơi, nên vừa chơi vừa giữ vai trò xác nhận hành động."
- **Việc cần làm**: khung hiện tại là sơ đồ tóm tắt, **chưa phải use case UML chuẩn**. Nếu hội đồng yêu cầu UML, thay bằng hình use case trong báo cáo.

### Slide 25 — Thiết kế lớp (60s) · chèn sau slide 13 (hoặc giữ làm slide phụ khi hỏi đáp)
- **Hình**: 6 khối: Station/Holdable → XxxNetworkAdapter → XxxUIController; hàng dưới: ItemData · Core + Network.Core · Manager (Order, Score, Level).
- **Nói**: "Mỗi đối tượng trong game được tách làm hai phần: phần logic chạy cục bộ, và một Adapter mạng bọc bên ngoài để gửi RPC và giữ NetworkVariable. Giao diện không gọi mạng trực tiếp mà lắng nghe sự kiện từ Adapter. Nhờ vậy logic không phụ thuộc mạng, và phần đồng bộ nằm gọn một chỗ."
- **Việc cần làm**: khung này chỉ minh họa mẫu Adapter, **chưa phải sơ đồ lớp thật**. Thay bằng class diagram trong báo cáo nếu dùng. Nên đối chiếu lại tên lớp với code trước khi đưa cho hội đồng.

### Nếu dùng cả ba thì cắt ở đâu
- Gộp slide 22 (Cảm ơn) vào slide 21: bớt 1 slide.
- Gộp slide 10 vào slide 9 (cùng bài toán input): bớt khoảng 1 phút.
- Tổng sẽ là khoảng 23 slide (22 hiện tại + 3 − 2 gộp), vượt mức 15–18 bạn đặt. Vì vậy nên chọn 1–2 slide trong ba, hoặc để slide 25 làm slide phụ cho phần hỏi đáp.

---

## 🎬 CLIP QUÁ TRÌNH LÀM: tổng hợp (không phải slide riêng, chèn ngay lúc đang nói về vấn đề đó)

Ý đồ: khi trình bày từng vấn đề, **bật một đoạn clip quay lúc nhóm đang làm vấn đề đó** (hoặc lỗi cũ), để hội đồng thấy đây là sản phẩm nhóm tự nghiên cứu, thử sai và sửa. Trên slide có **ô viền cam "CLIP LÚC ĐANG LÀM"** ở các slide 9, 10, 11, 12, 13; slide 15–17 thì ảnh 1 có thể thay bằng clip.

| Slide | Clip (mốc commit trong git) | Gợi ý nội dung quay |
|---|---|---|
| 9 · Case 1 | 08/09 *2 player nhặt item* (`c3ba420d`) · 16/09 *client tương tác với plate* (`3e078aea`) · 18/09 *chạy được logic Plate trên Client* (`fc7e760c`) | 2 máy nhặt, thả đồ; lỗi lệch khi client nhặt |
| 10 · Case 2 | 09/11 *NetworkTransform gây giật cục CarryingHoldable* (`00b36136`) · 09/11 *đồng bộ playerMover cho client* (`cae39ff5`) | nhân vật cầm đồ giật, rồi mượt |
| 11 · Case 3 | 30/10 *Client không load được networkObject* (`e10d677a`) · 20/11 *loading gameplay chỉ tắt khi tải đủ* (`8a256f52`) | máy vào sau thiếu đối tượng, rồi đủ |
| 12 · Case 4 | 25/09 *Pot CookProgressUI* (`462efea7`) · 03/10 *Pot v3* (`341e21a8`) | thanh nấu bản đầu |
| 13 · Case 5 | 10/09 *network pooling* (`65a3d529`) · 29/10 *luồng vào gameplay* (`764c59e4`) · 19/11 *màn loading che map đến khi spawn xong* (`53d47954`) | spawn/despawn; vào ván 3 máy |
| 15 | 05/10 *Login Google* (`eb178388`) · 02–04/11 *recovery account* | đăng nhập Google, khôi phục tài khoản |
| 16 | 30/10 *new Leaderboard + friend* (`1d469ed0`) · 06/12 *đồng bộ trạng thái bạn bè* (`53b05f95`) | danh sách bạn, lời mời |
| 17 | 27/09 *Mainmenu + Lobby + Setting* (`e4824ab5`) · 22/10 *Kick out Lobby*, *player Ready* (`599b9d75`, `a659d003`) · 08/11 *STABLE UI/UX lobby* (`18d10d8e`) | phòng chờ, Kick, Ready |

**Cách lấy clip từ bản cũ mà không đụng bản chính** (chạy ở thư mục `H:\Unity\PTIT\Panic-Kitchen`; thay `<hash>` bằng mã commit ở bảng trên):
```powershell
git worktree add H:\Unity\PK-old\<hash> <hash>
```
Rồi mở thư mục đó bằng Unity (lần đầu import khá lâu), quay clip, xong thì xóa bằng `git worktree remove H:\Unity\PK-old\<hash>`. Nếu bạn đã có sẵn video quay lúc làm (điện thoại, OBS), dùng luôn thì nhanh hơn.

**Lưu ý khi dùng**:
- Mỗi clip **3–8 giây**, loop, **không tiếng**; bật lúc nói tới vấn đề, tắt khi chuyển ý.
- Khi bật clip nói rõ **ngày làm** (ví dụ "hồi tháng 9") để thấy quá trình.
- Một lỗi cũ chỉ có giá trị nếu đi kèm câu "và đây là cách nhóm em giải". Đừng để clip lỗi mà không có phần giải.
- Chọn clip nào quay được dễ thì quay; **không bắt buộc đủ 8 clip**. Ưu tiên: slide 10 (giật), 9 (lệch khi nhặt), 13 (vào ván).

---

## Chuẩn bị Q&A (không đưa lên slide)

| Câu hỏi | Gợi ý trả lời |
|---|---|
| Host thoát thì sao? | "Ván kết thúc an toàn, các máy về menu, không treo. Đây là hạn chế của mô hình Host-Authoritative; hướng giải là Dedicated Server hoặc chọn Host mới." |
| Host có lợi thế 0 ms? | "Có, trong tranh chấp cùng lúc Host thắng ổn định. Với co-op chơi cùng bạn bè điều này chấp nhận được; nếu làm game đối kháng thì cần bù độ trễ hoặc server riêng." |
| Sao nhặt/thả phải chờ Host còn di chuyển thì không? | "Nhóm em phân loại theo ảnh hưởng: ảnh hưởng người khác thì Host chốt, chỉ ảnh hưởng mình thì chạy cục bộ để mượt." |
| Client gửi vị trí giả được không? | "Vị trí nhân vật do máy chủ nhân vật quyết (owner-authority) nên về lý thuyết có thể bị gian lận. Với game co-op bạn bè, nhóm chấp nhận đánh đổi này để ưu tiên độ mượt; các thao tác ảnh hưởng điểm số đều do Host kiểm duyệt." |
| Vì sao không dùng Unity Lobbies? | "Để lobby gắn với tài khoản, bạn bè, lời mời và trạng thái ván trên một hệ thống; Relay chỉ dùng làm đường truyền." |
| Vì sao dùng NGO mà không dùng Mirror/Photon? | "Tích hợp sẵn Relay xuyên NAT, không tốn máy chủ, thư viện chính chủ của Unity, để tập trung vào bài toán đồng bộ." |
| Chống gian lận kết quả? | "Server tự tính sao theo catalog, chống ghi trùng bằng ResultId, level lạ bị từ chối." |
| Kiểm thử thế nào? | "Theo nhóm chức năng (xác thực, bạn bè, lobby, gameplay) và ca bất thường (rớt mạng, Host thoát, phòng đầy, thao tác đồng thời); chạy trên 3 máy thật và ParrelSync." |
| Phần việc của từng người? | Nêu 1 câu theo bảng đóng góp trong báo cáo (điền đúng tên). |

## Mẹo trình bày

- Mỗi slide mechanism có **tiêu đề dạng câu hỏi hoặc tình huống**, không dùng nhãn kỹ thuật làm tiêu đề.
- Đọc chậm ở slide 5, 6, 7, 8, 9, 12, 13, 19; lướt nhanh ở slide 2, 15, 16, 18.
- Quay lại câu hỏi mở đầu ở slide 20: *"Ba máy ở ba nơi, nhưng cùng thấy một căn bếp."*
- Tập lại bằng đồng hồ ít nhất 3 lần; slide 21 là phần co giãn khi lố giờ.
