# Đề xuất chỉnh khung và nội dung slide (để chọn và sửa)

> Mục tiêu: người **chưa từng thấy dự án** đọc slide vẫn hiểu *đang nói về cái gì, vì sao nó khó, và nhóm đã giải thế nào*. Ở mỗi slide có 2–3 phương án, đánh dấu ⭐ là phương án mình đề xuất. Bạn chọn, sửa chữ, rồi mình dựng lại file PPTX.

## 1. Chẩn đoán: vì sao người mới đọc không hiểu

| # | Vấn đề trong bản hiện tại | Hệ quả |
|---|---|---|
| 1 | **Chưa có hình game nào.** Slide 3–14 nói về game nhưng người xem chỉ thấy sơ đồ | Không hình dung được "nhân vật", "đĩa", "nồi" là gì |
| 2 | **Tiêu đề là nhãn, không phải thông điệp** ("Module 2: Tranh chấp đồng thời") | Đọc tiêu đề xong vẫn không biết slide muốn chứng minh điều gì |
| 3 | **Thuật ngữ chưa định nghĩa**: Host, Client, Relay, ServerRpc, NetworkVariable, ACK, spawn, tick | Người xem bị "lạc" ngay từ slide 5–6 và không lấy lại được |
| 4 | **Thứ tự: công nghệ trước, hiểu game sau** (slide 6–9 chưa có bối cảnh) | Danh sách công nghệ không gắn với vấn đề nào |
| 5 | **Slide viết cho người nói**, không tự đứng được | Bạn mà quên một câu là slide mất nghĩa |
| 6 | Slide 4 tả game bằng ngôn ngữ kỹ thuật ("state machine", "shared state") | Người chưa chơi không biết game chơi ra sao |

## 2. Nguyên tắc sửa (áp dụng cho mọi slide)

1. **Tiêu đề = một câu nói được điều cần nhớ**, ví dụ "Hai người cùng nhặt một đĩa: Host quyết định" thay vì "Module 2".
2. **Dòng phụ ngay dưới tiêu đề (1 câu đời thường)**, giải thích slide này trả lời câu hỏi nào.
3. **Mỗi khái niệm kỹ thuật đi kèm một phép ví von hoặc 1 hình game** ở lần xuất hiện đầu tiên.
4. **Hiện game trước, kỹ thuật sau.**
5. **Mỗi module theo một khuôn cố định:** Tình huống trong game → Vì sao khó → Cách giải → Kết quả. Người xem luôn biết mình đang ở bước nào.

## 3. Khung slide đề xuất (18 slide)

| # | Slide mới | Thay đổi so với bản cũ |
|---|---|---|
| 1 | Bìa | Giữ |
| 2 | Mục lục | Đổi thành 4 câu hỏi (xem phương án) |
| **3** | **Panic Kitchen là gì?** | **MỚI**: ảnh + 1 câu mô tả |
| **4** | **Một ván chơi diễn ra thế nào** | Thay slide 4 cũ: có ảnh từng bước, bỏ ngôn ngữ kỹ thuật |
| 5 | Bài toán: hai người, một chiếc đĩa | Giữ hook, chuyển xuống sau khi người xem đã biết game |
| **6** | **6 thuật ngữ cần biết** | **MỚI**: bảng thuật ngữ bằng hình |
| 7 | 5 bài toán khó | Đổi câu chữ sang ngôn ngữ đời thường |
| 8 | Công nghệ sử dụng | Gắn mỗi công nghệ với bài toán nó giải |
| 9 | Hệ thống gồm những gì (use case) | Đổi thành luồng người dùng 3 giai đoạn (có phương án) |
| 10 | Kiến trúc: 3 đường liên lạc | Thêm ví von |
| 11 | Vì sao chọn Host làm "trọng tài" | Đổi tiêu đề |
| 12 | Module 1: 4 người ở 4 nhà vào cùng một phòng | Đổi tiêu đề thành câu hỏi |
| 13 | Module 2: Hai người cùng nhặt một đĩa | Thêm ảnh game, đổi tiêu đề |
| 14 | Module 3: Gửi ít dữ liệu nhất mà vẫn mượt | Đổi tiêu đề, thêm ví von |
| 15 | Module 4: Tài khoản, bạn bè, phòng chơi | Đổi tiêu đề |
| 16 | Quy mô công việc | Giữ |
| 17 | Demo | Giữ |
| 18 | Kết luận + Cảm ơn/Hỏi đáp | Gộp kết luận và cảm ơn nếu thiếu giờ |

Thêm 2 slide mới (3 và 6) làm tổng tăng lên 18; bù thời gian bằng cách **rút slide 9 (use case) xuống 30 giây**.

---

## 4. Phương án chi tiết từng slide

### Slide 2 — Mục lục
- **A ⭐ Mục lục dạng 4 câu hỏi**: ① Đây là game gì? ② Vì sao đồng bộ nhiều người chơi là khó? ③ Nhóm giải quyết thế nào? ④ Chạy thật trông ra sao?
- **B** Giữ mục lục dạng tên phần như hiện tại.

### Slide 3 — Panic Kitchen là gì? (MỚI)
- **Tiêu đề A ⭐**: "Panic Kitchen: game nấu ăn phối hợp, 2–4 người chơi qua Internet"
- **Hình**: 1 ảnh gameplay lớn (cảnh bếp có 2–3 nhân vật).
- **Chữ**: 3 gạch ngắn: *Nấu theo đơn hàng trong thời gian giới hạn · Mỗi người một máy, ở các nhà khác nhau · Phải phối hợp mới hoàn thành.*
- **Tiêu đề B**: "Đồ án xây dựng một game trực tuyến để nghiên cứu đồng bộ trạng thái mạng" (nhấn học thuật hơn, bớt "game").
- **Hình thay thế**: GIF 10 giây thay ảnh tĩnh.

### Slide 4 — Một ván chơi diễn ra thế nào
- **A ⭐ 5 bước có ảnh nhỏ**: Lấy nguyên liệu → Thái → Nấu → Ghép lên đĩa → Giao món. Dưới mỗi ảnh chỉ 1 câu đời thường ("bỏ vào nồi và canh lửa"), không dùng "state machine".
- **B** Chỉ 1 ảnh chú thích bằng mũi tên (annotated screenshot): đánh dấu thớt, nồi, quầy giao, bảng đơn hàng.
- Dòng phụ: "Trong lúc đó, các máy phải luôn thấy *cùng một căn bếp*."

### Slide 5 — Bài toán: hai người, một chiếc đĩa
- **A ⭐ Giữ hook**, thêm dòng đáp án gợi mở: "Hệ thống phải chọn đúng một chủ."
- **B So sánh 1 máy và 4 máy**: Bên trái "Game 1 người: một máy, một sự thật". Bên phải "Game 4 người: 4 máy, 4 phiên bản của căn bếp, phải ép chúng giống nhau 30 lần mỗi giây".
- **C** Hook bằng một câu hỏi khán giả: "Nếu thầy cô và bạn cùng chạm vào một chiếc đĩa thì ai được?"

### Slide 6 — 6 thuật ngữ cần biết (MỚI)
Mỗi thẻ: biểu tượng + từ + 1 dòng ví von.

| Thuật ngữ | Phương án diễn đạt |
|---|---|
| **Host** | "Máy của một người chơi, kiêm làm *trọng tài* của cả ván" |
| **Client** | "Máy của những người còn lại" |
| **Đồng bộ trạng thái** | "Làm cho mọi máy thấy cùng một căn bếp" |
| **Độ trễ (latency)** | "Thời gian một tin nhắn đi từ máy này sang máy kia" |
| **Tranh chấp** | "Hai người cùng làm việc với một vật" |
| **Relay** | "Tổng đài chuyển tiếp, giúp hai máy ở hai mạng khác nhau nói chuyện được" |

- **Phương án rút gọn**: chỉ 4 thẻ (Host, Client, Đồng bộ, Relay) nếu thiếu giờ.
- **Phương án thay**: không làm slide riêng mà gắn chú thích từng thuật ngữ ngay tại slide đầu tiên dùng nó (nhẹ hơn nhưng dễ sót).

### Slide 7 — 5 bài toán khó
Đổi câu chữ từng dòng sang đời thường:

| Hiện tại | Đề xuất |
|---|---|
| Kết nối xuyên mạng | **Làm sao hai nhà ở hai mạng khác nhau vào chung một phòng?** |
| Vào ván đồng bộ | **Làm sao cả bốn máy bắt đầu cùng lúc, kể cả máy tải chậm?** |
| Tranh chấp đồng thời | **Hai người cùng nhặt một đĩa thì ai được?** |
| Băng thông & bộ nhớ | **Làm sao gửi ít dữ liệu nhất mà vẫn mượt?** |
| Dịch vụ ngoài trận | **Tài khoản, bạn bè, phòng chơi lưu ở đâu, bảo mật ra sao?** |

### Slide 8 — Công nghệ sử dụng
- **A ⭐ Gắn công nghệ với bài toán**: mỗi nhóm thêm 1 dòng "dùng để làm gì" (ví dụ *Unity Relay → để hai mạng khác nhau nối được mà không cấu hình*).
- **B** Giữ bảng tên công nghệ như cũ, dành thời gian nói bằng lời.

### Slide 9 — Hệ thống gồm những gì
- **A ⭐ Luồng người dùng 3 giai đoạn** (dễ hiểu hơn use case cho người mới): *Đăng nhập → Vào phòng chờ cùng bạn → Chơi và xem kết quả*. Mỗi giai đoạn liệt kê 3–4 chức năng.
- **B** Giữ sơ đồ use case UML từ báo cáo (Hình 2.1), nói 30 giây.
- **C** Bỏ slide này nếu quá giờ; use case đã nằm trong báo cáo.

### Slide 10 — Kiến trúc: 3 đường liên lạc
- **A ⭐ Thêm ví von đời thường** cạnh mỗi đường: *REST = gửi thư có đảm bảo (đăng ký, đăng nhập) · SignalR = nhắn tin tức thời (lời mời kết bạn) · NGO qua Relay = gọi điện trực tiếp trong lúc chơi*.
- **B** Giữ sơ đồ kỹ thuật như cũ.
- Câu chốt giữ nguyên: "Backend không chạm vào dữ liệu gameplay."

### Slide 11 — Vì sao Host là "trọng tài"
- **Tiêu đề A ⭐**: "Một máy làm trọng tài: mọi quyết định quan trọng do Host chốt"
- **Tiêu đề B**: "Chọn mô hình điều phối: Host-Authoritative" (giữ như cũ).
- **Ví von**: "Giống trận đấu cần một trọng tài; nếu ai cũng tự phán thì sẽ cãi nhau."
- Bảng "Ai quyết định gì" giữ nguyên, bỏ bảng 3 mô hình nếu cần nhường chỗ cho hình.

### Slide 12 — Module 1
- **Tiêu đề A ⭐**: "Làm sao bốn người ở bốn mạng khác nhau vào cùng một ván?"
- Chia 2 nửa: *Bước 1: Nối được với nhau (mã phòng 6 số, Relay)* · *Bước 2: Bắt đầu cùng lúc (điểm danh trước khi chơi)*.
- **Ví von bắt tay hai bước**: "Giống điểm danh trước chuyến đi: đủ người mới xuất phát, thiếu ai thì hoãn."
- Dòng phụ: "ACK = xác nhận 'đã nhận đủ'".

### Slide 13 — Module 2
- **Tiêu đề A ⭐**: "Hai người cùng nhặt một đĩa: Host nhận lần lượt, người đến trước thắng"
- **Thêm 1 ảnh gameplay** (hai nhân vật cùng một đĩa) đặt cạnh sơ đồ tuần tự.
- **Ví von**: "Như hai người cùng giật một tờ phiếu ở quầy: nhân viên chỉ nhận từng người một."
- **Giải nghĩa bên lề**: "ServerRpc = yêu cầu gửi lên Host · NetworkVariable = giá trị tự cập nhật xuống mọi máy".

### Slide 14 — Module 3
- **Tiêu đề A ⭐**: "Gửi ít dữ liệu nhất mà vẫn mượt: chỉ gửi thay đổi, và gửi công thức"
- **Ví von cho nồi nấu**: "Thay vì báo 'đã chín 10%, 11%, 12%...' liên tục, Host chỉ báo 'bắt đầu nấu lúc 10h00, mất 20 giây'; mỗi máy tự nhìn đồng hồ chung để vẽ thanh tiến độ."
- **Ví von Object Pool**: "Rửa và dùng lại đĩa thay vì mua đĩa mới mỗi lần."
- Có thể chọn **bỏ cột "Cách thông thường"** cho bảng nhẹ hơn.

### Slide 15 — Module 4
- **Tiêu đề A ⭐**: "Tài khoản, bạn bè, phòng chơi: do Backend riêng lo"
- **Dòng phụ**: "Phần này giống một website thông thường, nhưng phải chạy cùng lúc với game."
- Chọn **1 con số bảo mật** để nhấn mạnh thay vì liệt kê hết 4 ô (ví dụ: "kết quả ván do server tự tính, client không thể tự khai điểm").

### Slide 16 — Quy mô công việc
- **A ⭐** Giữ 6 con số, thêm dòng chú thích 1 câu: "Con số cho thấy đây là một hệ thống hoàn chỉnh, không phải demo kỹ thuật."
- **B** Bỏ slide nếu cần thêm thời gian cho demo.

### Slide 17 — Demo
- **A ⭐** Trước khi demo nói 1 câu: "Chúng ta sẽ thấy lại 5 điều vừa nói: kết nối qua mã phòng, bắt đầu cùng lúc, tranh chấp, đồng bộ nấu ăn, rớt mạng."
- **B** Giữ như hiện tại.

### Slide 18 — Kết luận và cảm ơn
- **A ⭐ Gộp**: nửa trên 3 ý đã đạt, nửa dưới 2 hướng phát triển, cuối cùng chữ "Xin cảm ơn, sẵn sàng trả lời câu hỏi".
- **B** Tách thành 2 slide như cũ.

---

## 5. Việc bạn cần chuẩn bị để mình dựng lại

- [ ] 3–4 ảnh chụp màn hình game: (1) toàn cảnh bếp có vài nhân vật, (2) cảnh thái/nấu, (3) hai nhân vật cạnh một đĩa, (4) bảng đơn hàng hoặc màn tổng kết.
- [ ] (Tùy chọn) 1 GIF 10 giây gameplay.
- [ ] Chọn phương án ở các mục có nhiều lựa chọn (mục 2, 3, 4, 5, 6, 9, 10, 11, 14, 15, 18).
- [ ] Cho biết có làm 18 slide hay giữ 17.
