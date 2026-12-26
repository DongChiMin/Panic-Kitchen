# Kịch bản: mở đầu chương 2 bằng một quả cà chua

Đi kèm thiết kế Canva "Slide tạm DATN" (10 slide; file `Slide-NhatCaChua-v3.pptx` chỉ có 5 slide đầu). Lời nói này cũng có trong phần ghi chú của từng slide.

## Slide 1: Nhặt một quả cà chua, chuyện gì xảy ra? (khoảng 50 giây)

| Chỉ vào | Nói |
|---|---|
| Tiêu đề | Trước khi nói về mạng, em xin lấy một thao tác nhỏ nhất trong game: nhặt một quả cà chua, trong trường hợp chỉ có một người chơi. |
| Ô 1 | Người chơi nhấn Space. Lúc này mới chỉ có một ý định. |
| Ô 2 | Quanh nhân vật có một vùng quét, gọi là ObjectDetector. Vật nào nằm trong vùng thì được xét, và game chọn vật gần nhất. Ở đây là quả cà chua, không phải bắp cải, còn miếng phô mai thì nằm ngoài vùng. |
| Ô 3 | Game kiểm tra: có vật để nhặt không, và tay có đang trống không. |
| Ô 4 | Nếu được, game ghi nhận: tay đang cầm cà chua. |
| Ô 5 | Cuối cùng mới đến hình ảnh: quả cà chua xuất hiện trên tay nhân vật. |
| Khung đỏ | Chơi một mình thì chỉ cần vậy. Nhưng khi nhiều người cùng chơi, mỗi người một máy, thì trong 5 bước này, những bước nào phải thay đổi? |

*(Dừng một nhịp rồi mới chuyển slide.)*

## Slide 2: Khi chơi qua mạng, những gì thay đổi? (khoảng 60 giây)

| Chỉ vào | Nói |
|---|---|
| Tiêu đề | Vẫn là 5 bước đó, nhưng khi qua mạng thì chúng được chia ra cho các máy khác nhau. |
| Ô 1, mũi tên lên | Máy A không tự nhặt nữa. Nó chỉ gửi lên Host một ý định: "tôi vừa bấm nhặt". |
| Ô 2 | Host là máy đi tìm vật, dựa trên vị trí nhân vật A ở phía Host, chứ không nghe máy A khai là nhặt vật nào. |
| Ô 3, nhãn MỚI | Bước kiểm tra có thêm một câu hỏi mà chơi một mình không cần: quả cà chua đã có ai cầm chưa? Nếu hai người cùng bấm, Host xử lý lần lượt, người đến trước được, người đến sau thì không. |
| Ô 4, mũi tên xuống | Dữ liệu ghi nhận cũng khác: không chỉ là "đang cầm cà chua", mà phải là "ai đang cầm". Host gửi kết quả này xuống mọi máy. |
| Ô 5 | Mọi máy, kể cả máy A, cùng hiển thị cà chua trên tay A. |
| Khung đỏ | Tóm lại: gửi ý định lên, Host quyết định, gửi kết quả xuống. Đó mới chỉ là một quả cà chua. Trong một màn chơi còn rất nhiều thành phần khác cũng phải trả lời những câu hỏi như vậy. |

## Slide 3: 20 thành phần cần đồng bộ (khoảng 40 giây)

| Chỉ vào | Nói |
|---|---|
| Tiêu đề | Đó mới chỉ là một thao tác nhặt một quả cà chua. Trong một màn chơi, chúng em phải làm việc tương tự cho 20 thành phần, chia thành bốn nhóm. |
| Cột Nhân vật | Di chuyển và các thao tác của người chơi, trong đó nhặt đồ chính là ví dụ vừa rồi. |
| Cột Vật phẩm | Nguyên liệu, đĩa và nồi, mỗi loại có luật riêng. |
| Cột Trạm | Sáu loại, từ bếp, thớt, bồn rửa cho đến nơi nộp món. |
| Cột Điều phối ván | Đơn hàng, điểm, thời gian, tổng kết, vào ván và tạm dừng, là phần cả phòng cùng dùng chung. |
| Khung đỏ | Vậy làm sao để tất cả hiển thị đồng bộ trên mọi máy mà gói tin vẫn nhẹ? Em xin đi vào ba trường hợp tiêu biểu. |

## Slide 4: Hai người nhặt gần như cùng lúc thì sao? (khoảng 50 giây)

| Chỉ vào | Nói |
|---|---|
| Tiêu đề | Ở slide trước, em đã nói: để mọi máy cùng thấy A cầm cà chua, máy A gửi thông tin lên Host, rồi Host đẩy xuống các máy khác. Nhưng nếu hai người nhặt gần như cùng lúc thì sao? |
| Mốc 0, 10 | Trước hết là một cách làm sai. A bấm Space, máy A tự chạy logic, cầm luôn, rồi báo lên Host: "tôi là A, tôi đã cầm cà chua". 10 mili giây sau, B cũng làm y như vậy. |
| Mốc 50, 60 | Host nhận tin của A và ghi A cầm. Ngay sau đó nhận tin của B và ghi đè thành B cầm. Host chuyển tiếp cả hai tin đi. |
| Khung đỏ | Kết quả: Host và máy A nghĩ B đang cầm, còn máy B lại nghĩ A đang cầm. Chỉ cần mạng của ai nhanh chậm khác đi là kết quả cũng khác. |
| Khung xám | Vì vậy chúng em cần thiết kế một nguồn logic duy nhất. |

## Slide 5: Thiết kế của nhóm, luật chỉ chạy ở Host (khoảng 50 giây)

| Chỉ vào | Nói |
|---|---|
| Mốc 0, 10 | Trong thiết kế của nhóm, máy người chơi không tự cầm. A bấm Space thì chỉ gửi yêu cầu lên Host, 10 mili giây sau B cũng gửi yêu cầu. |
| Mốc 50 | Host nhận yêu cầu của A trước: chưa ai cầm, ghi A đang cầm và gửi kết quả cho mọi máy. |
| Mốc 60 | Yêu cầu của B tới sau, Host kiểm tra lại: đã có A cầm, bỏ qua. |
| Mốc 100 | Cuối cùng cả hai máy đều thấy A cầm. |
| Cái giá | A phải chờ một vòng mạng mới thấy cà chua lên tay, đổi lại dữ liệu luôn đúng. Nguyên tắc này cũng dùng cho ghép đồ, nộp món, đơn hàng, điểm và trạng thái chín hay cháy. |

## Slide 6: Cùng một cách làm cho các tương tác khác (khoảng 40 giây)

| Chỉ vào | Nói |
|---|---|
| Tiêu đề | Nhặt cà chua chỉ là một ví dụ. Các tương tác khác làm thay đổi ván chơi cũng đi đúng ba bước này. |
| Dòng "Gửi yêu cầu → Host xử lý → Mọi máy nhận kết quả" | Máy người chơi chỉ báo em muốn làm gì. Host kiểm tra có hợp lệ không rồi mới đổi dữ liệu. Sau đó mọi máy nhận cùng một kết quả. |
| ① Ghép vào đĩa | Bỏ nguyên liệu vào đĩa: Host kiểm tra đĩa có nhận được không, rồi mọi máy đổi hình món. |
| ② Chặt | Chặt: Host kiểm tra tay có rảnh không, chặt xong thì Host đổi sang nguyên liệu đã chặt. |
| ③ Ném | Ném: Host kiểm tra có ném được không, mọi máy thấy vật bay. |
| ④ Bỏ thùng rác | Bỏ rác: đĩa và nồi chỉ đổ phần bên trong, không mất đĩa nồi. |
| ⑤ Giao món | Giao món: máy người chơi chỉ báo là bấm Space ở quầy. Host kiểm tra đĩa có khớp đơn nào không, tính điểm, rồi đơn và điểm đổi trên mọi máy. |
| Câu chốt | Nhờ vậy, thêm một tương tác mới thì nhóm chỉ cần viết luật ở Host và phần hiển thị ở các máy. |

## Slide 7: Di chuyển, chỗ nhóm phá luật của chính mình (khoảng 60 giây)

Video `Video-DiChuyen-MoPhong.mp4` dài 8 giây, đã chèn trên slide. Khi trình chiếu, cho chạy video rồi nói câu ở dòng "Video".

| Chỉ vào | Nói |
|---|---|
| Tiêu đề | Em vừa nói luật chỉ chạy ở Host. Bây giờ em sẽ phá luật đó, riêng cho việc di chuyển. |
| Video | Mời thầy cô xem cùng một lần bấm phím. Bên trái chờ Host: bấm rồi nhân vật mới đi, nhả phím rồi vẫn còn đi. Bên phải đi ngay. Đây là mô phỏng, độ trễ được phóng đại. |
| (tiếp) | Thực tế độ trễ khoảng 100 ms, tức 6 khung hình ở 60 FPS. Nhặt đồ thì thỉnh thoảng mới chờ một lần, còn di chuyển thì lúc nào cũng chờ. |
| Bảng | Vậy có được phép bỏ Host không? Quả cà chua thì hai người giành được, nên cần một trọng tài. Còn nhân vật của A chỉ A điều khiển, không ai giành. Vì vậy máy A tự cho nhân vật đi ngay rồi báo vị trí cho mọi người, máy khác nội suy cho mượt. |
| Dòng cái giá | Cái giá là Host tin vị trí máy gửi lên. Với game co-op chơi cùng bạn bè, nhóm chấp nhận điều này. |

## Slide 8: Cái nồi nấu thế nào (khoảng 30 giây)

| Chỉ vào | Nói |
|---|---|
| Tiêu đề | Phần thứ ba là tiến độ nấu. Trước khi nói về mạng, em giải thích cái nồi hoạt động thế nào. |
| Cho đồ vào, Đặt lên bếp | Người chơi cho nguyên liệu đã thái vào nồi, rồi đặt nồi lên bếp, thanh tiến độ bắt đầu chạy. |
| Chín, Cháy | Đầy thanh là chín, hiện dấu tick. Để lâu trên bếp thì nồi cảnh báo rồi cháy, phải đổ bỏ. |
| Nhấc ra | Đang nấu mà nhấc ra thì thanh đứng yên, đặt lại thì chạy tiếp. Vậy làm sao để mọi máy cùng thấy thanh này giống nhau? |

## Slide 9: Tiến độ nấu, cách 1: gửi % liên tục (khoảng 30 giây)

| Chỉ vào | Nói |
|---|---|
| Tiêu đề | Cách dễ nghĩ nhất là Host gửi % liên tục cho mọi máy. |
| Video trên, "Mạng ổn định" | Khi mạng ổn định, các gói tới đều, thanh ở máy chơi bám theo Host, chỉ chậm một chút. |
| Video dưới, lúc các gói xếp hàng | Khi mạng lag, Host vẫn gửi đều nhưng gói bị kẹt trên đường, thanh ở máy chơi đứng lại. |
| Video dưới, lúc thanh nhảy | Rồi các gói tới dồn một lúc, thanh nhảy vọt, dù không ai đụng vào nồi. |
| Dòng dưới cùng | Một nồi nấu 8 giây tốn khoảng 240 gói, tốn gói mà vẫn giật. |

## Slide 10: Tiến độ nấu, cách 2: gửi mốc, mỗi máy tự tính (khoảng 45 giây)

| Chỉ vào | Nói |
|---|---|
| Tiêu đề | Cách nhóm làm: Host chỉ gửi thông tin khi bếp bật hoặc tắt. |
| Khối vuông chạy trong video | Ví dụ này chỉ có 3 gói: đặt lên bếp, nhấc ra, đặt lại. |
| "1 gói tin = lúc bắt đầu + % đã nấu" | Mỗi gói mang lúc bắt đầu và % đã nấu, kèm trạng thái bật/tắt và tổng thời gian nấu. |
| Công thức | Máy chơi tự tính tiến độ theo công thức này, nên giữa hai lần gửi thanh tăng đều. |
| Câu chốt | Không phải gửi % liên tục. Chín hay cháy vẫn do Host quyết định. |

## Slide 11: Cùng cơ chế cho các thanh tiến trình khác (khoảng 30 giây)

| Chỉ vào | Nói |
|---|---|
| Tiêu đề, ảnh gameplay | Ý tưởng này không chỉ dùng cho nồi mà cho các thanh tiến trình khác trong màn chơi. |
| Thời gian đơn, đồng hồ màn | Thời gian chờ của đơn hàng và đồng hồ màn chơi: mỗi máy tự đếm. |
| Nấu, chặt, rửa đĩa | Ba thao tác trong bếp cũng vậy: Host chỉ báo lúc bắt đầu và lúc dừng. |
| Dòng chữ cuối | Không máy nào phải nhận % liên tục. Kết quả vẫn do Host quyết định. |

## Nếu hội đồng hỏi kỹ

- **Các thanh tiến trình có dùng chung công thức không?** Không. Nồi và đồng hồ màn tính theo giờ Host. Chặt, rửa đĩa và thời gian đơn thì mỗi máy tự đếm từ lúc nhận được tin, nên có thể lệch nhau khoảng độ trễ mạng. Giống nhau ở chỗ không gửi % liên tục.

- **Chín rồi bao lâu thì cháy?** Còn 4 giây an toàn, rồi 5 giây cảnh báo dấu "!" nhấp nháy, sau đó cháy.
- **Slide 1 có phải code thật không?** Đây là ví dụ rút gọn để dễ hiểu. Trong game, bước 2, 3, 4 luôn chạy ở Host, như slide 2.
- **ObjectDetector quét khi nào?** Quét liên tục mỗi 0,05 giây trong bán kính 1, không đợi bấm nút. Khi có yêu cầu nhặt, Host lấy ngay vật đang được chọn sẵn.
- **Tay đang cầm đồ mà bấm Space thì sao?** Game không từ chối mà làm việc khác: thả xuống, đặt lên bàn, hoặc ghép vào đĩa, nồi.
- **Cà chua đặt trên bàn thì sao?** Vật dò ra là cái bàn, rồi game lấy cà chua từ bàn. Vì vậy ví dụ này dùng cà chua dưới sàn.
- **Máy A có phải chờ không?** Có, chờ một vòng mạng tới Host. Đổi lại không có chuyện hai người cùng cầm một quả.
- **Gửi lên, gửi xuống bằng gì?** Gửi lên bằng ServerRpc. Gửi xuống bằng NetworkVariable (ai đang cầm) và việc gắn vật vào nhân vật do NGO đồng bộ. Mỗi máy tự làm dáng cầm đồ và âm thanh.
- **Hai người nộp cùng một món khi chỉ có một đơn?** Host gỡ đơn cho người đến trước, người sau bị tính là giao sai.
- **Ném đồ có gì cần kiểm tra?** Có một nhịp chờ cho khớp animation, hết nhịp Host kiểm tra lại người đó còn cầm đúng món không rồi mới ném.
- **Mạng trễ thì sao?** Dữ liệu vẫn do Host quyết nên không lệch, nhưng vật đang sáng trên máy mình có thể khác vật Host chọn. Độ trễ cao chưa được kiểm thử.
- **A và B bấm cùng lúc thì ai được?** Yêu cầu nào tới Host trước thì được. Người làm Host có lợi hơn một chút vì không phải chờ mạng.
- **Ghép đồ vào đĩa thì giữ nhất quán thế nào?** Chỉ Host thêm nguyên liệu vào NetworkList sau khi kiểm tra công thức và trùng lặp, mỗi máy tự dựng hình món từ danh sách đó.
- **Con số 50 ms lấy ở đâu?** Đây là số ví dụ để minh họa, nhóm chưa đo độ trễ thực tế.
- **Ai bấm trước thì được à?** Không hẳn, yêu cầu nào tới Host trước thì được. Mạng của A chậm hơn thì B bấm sau vẫn có thể được.
- **Slide 5 nói luật chỉ chạy ở Host, sao di chuyển lại không?** Di chuyển do máy người chơi quyết để phản hồi nhanh. Những gì làm thay đổi trạng thái ván chơi (ai cầm gì, món, đơn, điểm) thì do Host quyết.
- **Máy người chơi gửi vị trí giả thì sao?** Hiện Host tin vị trí đó, nên có thể bị gian lận. Nhóm chấp nhận vì đây là game co-op.
- **Có client-side prediction cho nhặt đồ không?** Không. Nhặt, thả và ném đều chờ Host.
- **Thanh chặt trên các máy có khớp tuyệt đối không?** Không tuyệt đối, mỗi máy bắt đầu đếm khi nhận được tin nên lệch nhau khoảng độ trễ mạng. Kết quả chặt xong do Host quyết.
- **Con số 240 gói lấy ở đâu?** Tính từ cấu hình: 30 nhịp mỗi giây nhân 8 giây nấu. Đây là ước tính cho cách 1, nhóm không cài đặt và đo cách đó.
- **Đang nấu mà bỏ thêm nguyên liệu thì sao?** Host chia đôi phần đã nấu rồi gửi một mốc mới, các máy tính tiếp từ mốc đó.
- **Cách 2 mà gói mốc tới trễ thì sao?** Gói "bắt đầu" tới trễ: máy chơi vẫn tính từ giờ Host ghi trong gói, nên thanh vào đúng mức ngay (nhích một đoạn ngắn lúc đầu). Gói "dừng" tới trễ: máy chơi chạy lố một chút rồi kéo về đúng mức Host gửi.
