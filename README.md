# LA-316376_Builder_TranQuocTuan

Đây là bản em dựng lại cơ chế chính của game **Maze Out! – Tap Puzzle** bằng Unity (WebGL), gồm 5 màn chơi tăng dần độ khó, dữ liệu màn tách ra JSON và có sẵn bộ solver BFS để kiểm tra xem màn có giải được không.

- **Link chơi thử (WebGL):** https://tranqtuan2206.github.io/LA-316376_Builder_TranQuocTuan/
- **Engine:** Unity 
- **Tài nguyên:** Các hình pixel art em tự sinh bằng script (`Assets/Scripts/Editor/PixelArtGenerator.cs`, có dùng AI hỗ trợ viết code) và dùng font mặc định `LegacyRuntime.ttf` của Unity.

---

### 1. Bạn chọn game nào, và vì sao?

Mình chọn **Maze Out! – Tap Puzzle**. Sau khi tải cả 3 game về chơi thử thì em thấy game này luật khá gọn: chỉ cần chạm vào mũi tên có đường thẳng phía trước trống để nó thoát ra khỏi lưới.

Lý do chính em chọn game này cho bài 72 giờ là nó không bị nặng phần đồ họa 3D hay vật lý, nên em có thể dồn thời gian vào mấy thứ quan trọng hơn như làm cảm giác bấm cho mượt, tách dữ liệu màn ra JSON sạch sẽ và viết thêm bộ giải BFS để kiểm chứng màn chơi. Chưa kể bài toán của game này biểu diễn bằng lưới với bitmask khá đẹp, đo được rõ ràng màn nào giải được và khó cỡ nào.

---

### 2. Bạn làm được gì, chưa làm được gì?

**Phần em đã làm được:**
- Hoàn thiện cơ chế chơi chính: chạm vào mũi tên để kiểm tra tia thẳng phía trước (tính luôn trường hợp mũi tên tự chặn chính thân nó), đường trống thì mũi tên trườn cong theo đúng thân của nó rồi bay ra ngoài, còn bị chặn thì nhích nhẹ bật lại và mất 1 tim.
- Có đủ điều kiện thắng, thua (hết 3 tim hoặc hết giờ), nút chơi lại, menu chọn màn và đồng hồ đếm ngược chỉ bắt đầu chạy từ lúc chạm mũi tên đầu tiên.
- Tách phần logic (`BoardState`) khỏi phần animation (`ArrowView`), nên khi bấm hợp lệ là ô trên bàn được giải phóng ngay. Nên người chơi bấm liên tiếp nhiều mũi tên vẫn ăn luôn chứ không bị khựng chờ mũi tên trước bay xong. Camera cũng tự căn khung bàn chơi và dùng được cả chuột lẫn cảm ứng.
- Tách toàn bộ 5 màn ra file JSON trong `Assets/Resources/Levels/`. Muốn thêm màn 6 chỉ cần thả thêm `level_06.json` vào là game tự nạp và tự hiện nút chọn màn, không cần đụng vào code.
- Làm bộ kiểm tra màn gồm `LevelValidator` (bắt lỗi hình học như trùng ô, ngoài lưới, đứt đoạn) và `BfsSolver` (dùng bitmask + BFS kiểm tra giải được hay không, đếm độ sâu chuỗi phụ thuộc và báo rõ mấy mũi tên bị kẹt). Ngoài menu `Tools/MazeOut/3. Validate All Levels (BFS)` trong Unity Editor thì em có gắn luôn nút **Auto-Solve** trong game để test nhanh.
- Đã build WebGL khung dọc 9:16 vào thư mục `docs/` để chạy trực tiếp trên trình duyệt.

**Phần em chưa làm được:**
- Chưa làm âm thanh (SFX, nhạc nền) và hiệu ứng hạt nên cảm giác chơi vẫn hơi tĩnh.
- Lúc chạm trúng mũi tên bị chặn, mũi tên mới chỉ nhích ngắn tại chỗ rồi nháy đỏ chứ chưa trượt tới đụng sát vào mũi tên đang chắn ở xa. Ở mấy màn lưới lớn, người chơi đôi khi phải nhìn kỹ lại mới thấy cái nào đang chặn mình.
- Chưa có các tính năng mở rộng như bản gốc: booster (gợi ý 1 bước, đóng băng thời gian), hay kéo/zoom bàn chơi cho màn hình điện thoại nhỏ.
- Mới làm được công cụ kiểm tra màn tạo tay, chưa làm tool tự sinh màn ngẫu nhiên theo độ khó.

---

### 3. Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?

| Thông số | Màn 1 (`First Steps`) | Màn 2 (`Corner Turns`) | Màn 3 (`U-Turn Alley`) | Màn 4 (`Tight Quarters`) | Màn 5 (`The Labyrinth`) |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Lưới | 6×6 | 7×7 | 8×8 | 9×9 | 11×11 |
| Số mũi tên | 4 | 6 | 9 | 12 | 18 |
| Tỷ lệ lấp đầy | 36,1% | 59,2% | 76,6% | 87,7% | 87,6% |
| Tổng số khúc cua | 1 | 5 | 9 | 19 | 29 |
| Độ sâu phụ thuộc | 2 đợt (`3 → 1`) | 3 đợt (`2 → 2 → 2`) | 5 đợt | 8 đợt | 14 đợt |
| Thời gian | 60 giây | 75 giây | 90 giây | 105 giây | 120 giây |

Ở **Màn 1**, bàn 6×6 rất thoáng (chỉ phủ 36,1%), có đúng 4 mũi tên và 3 cái trong số đó bấm là ra ngay, chỉ để lại 1 chỗ chặn đơn giản cho người mới nhìn phát hiểu luật liền.

Sang tới **Màn 5**, lưới nở lên 11×11 với 18 mũi tên nằm sát nhau và có tới 29 khúc cua nên nhìn rối hơn hẳn. Quan trọng hơn là **độ sâu chuỗi phụ thuộc tăng lên 14 đợt**: sau 3 mũi tên mở đầu thì gần như mỗi lượt chỉ gỡ mở khóa được 1–2 mũi tên tiếp theo theo một chuỗi dài. Nếu không chịu dò ngược đường chặn từ ngoài vào trong mà bấm thử bừa là rất dễ mất sạch 3 tim.

Cách em tăng độ khó qua 5 màn:
1. **Màn 1 (`First Steps`):** Chủ yếu mũi tên ngắn, thẳng để người chơi làm quen luật thoát và hiểu thế nào là bị chặn.
2. **Màn 2 (`Corner Turns`):** Thêm các mũi tên bẻ góc chữ L (1 khúc cua) để tập nhìn đúng hướng đầu mũi tên thay vì bị đánh lừa theo hướng thân.
3. **Màn 3 (`U-Turn Alley`):** Cho xuất hiện mũi tên gập 2 khúc (dạng chữ U/Z) móc vào nhau, độ sâu tăng lên 5 đợt.
4. **Màn 4 (`Tight Quarters`):** Nén bàn chơi dày lên gần 88% và kéo dài chuỗi mở khóa tuần tự ở nửa sau màn.
5. **Màn 5 (`The Labyrinth`):** Gom hết các kiểu trên vào lưới 11×11 chật hẹp, nhiều hướng dễ nhìn nhầm và chuỗi phụ thuộc sâu 14 đợt dưới giới hạn 3 mạng.

---

### 4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?

- **Sửa cảm giác va chạm và thêm âm thanh trước:** Đây là chỗ mình thấy cải thiện trải nghiệm rõ nhất. Mình sẽ tận dụng luôn `blockerCell` và `blockerArrow` có sẵn trong `BoardState` để mũi tên bị chặn trượt tới sát chỗ va chạm rồi mới bật ngược lại, kèm nháy sáng ngay mũi tên đang chắn. Sau đó gắn thêm vài tiếng SFX cơ bản (thoát ra có tăng cao độ nhẹ khi bấm liên tiếp, đụng cản, thắng, thua) và rung nhẹ lúc mất tim.
- **Làm tool vẽ màn trực tiếp trong Editor và bộ sinh màn:** Hiện giờ sửa hay thêm màn vẫn phải ngồi chỉnh tọa độ trong file JSON khá tốn công và dễ nhầm. Mình muốn làm một cửa sổ Editor cho click vẽ mũi tên trực tiếp trên lưới, hiện luôn kết quả BFS và độ sâu phụ thuộc bên cạnh rồi xuất ra JSON. Xong bước đó sẽ viết thêm thuật toán sinh màn ngược (đặt mũi tên từ cuối về đầu) để tạo nhanh nhiều màn mà chắc chắn giải được.
- **Thêm nút Gợi ý (Hint) và mở rộng luật chơi:** Đổi nút Auto-Solve hiện tại (hoặc tách thêm nút Hint) để chỉ gợi ý 1 mũi tên đi được từ `BfsSolver` thay vì giải hộ hết màn. Sau đó thêm dần 1–2 yếu tố mới như ô tường cố định, lưu thời gian nhanh nhất từng màn và hỗ trợ kéo/zoom trên màn hình nhỏ.
- **Kiểm thử lại:** Test cảm ứng kỹ hơn trên nhiều máy điện thoại thật và viết thêm bộ unit test cho phần `Core` (`BoardState`, `LevelValidator`, `BfsSolver`) để về sau sửa luật không làm hỏng mấy màn cũ.

---

### 5. Nhật ký dùng AI

| Việc | Công cụ | AI làm gì | Bạn phải sửa gì |
|--- | :--- | :--- | :--- |
| Logic lõi & bộ giải BFS (`BoardState`, `LevelValidator`, `BfsSolver`) | Antigravity | Viết logic kiểm tra tia chặn (tính cả tự chặn thân), tách trạng thái bàn khỏi animation và viết bộ giải BFS dùng bitmask. | Kiểm thử trực tiếp luật va chạm và chạy kiểm chứng lại toàn bộ 5 màn bằng công cụ BFS trong Unity Editor. |
| Gameplay, điều khiển & giao diện (`GameManager`, `ArrowView`, `UILayoutBuilder`, `CameraFitter`) | Antigravity | Dựng luồng thắng/thua, hiệu ứng mũi tên trườn cong, nhận đầu vào chuột/cảm ứng và giao diện tự căn khung. | Tự đổi thông báo thua trong `GameManager.cs` sang tiếng Anh (`"Out of Lives"`, `"Time Up"`) và kiểm thử cảm giác bấm trên WebGL. |
| Sinh tài nguyên Pixel Art & công cụ Editor (`PixelArtGenerator`, `MazeOutEditorTools`) | Antigravity | Viết script tự sinh sprite pixel art, cấu hình import sắc nét và thêm menu kiểm tra màn chơi trong Editor. | Kiểm tra chất lượng hiển thị tài nguyên thực tế và chỉnh lại danh sách Scene trong Build Profiles (bỏ chọn `SampleScene.unity`). |
| Thiết kế dữ liệu 5 màn chơi JSON (`level_01.json` – `level_05.json`) | Antigravity | Tạo cấu trúc dữ liệu JSON và dựng 5 màn chơi tăng dần kích thước lưới, số khúc cua và độ sâu phụ thuộc. | Chơi thử trực tiếp và kiểm chứng độ khó, tính giải được của cả 5 màn bằng `Validate All Levels (BFS)` và `Auto-Solve`. |
| Deploy WebGL lên GitHub Pages | Antigravity | Hướng dẫn quy trình build WebGL và cấu hình deploy lên GitHub Pages. | Từ chối hướng CI/CD GitHub Actions rườm rà mà AI gợi ý ban đầu, chuyển sang tự build cục bộ vào `docs/`, tắt nén WebGL (`Disabled`) và bật GitHub Pages để có link chơi ngay. |
| Sửa lỗi treo logo Unity & cắt lẹm khung WebGL | Antigravity | Chẩn đoán lỗi treo logo do tiện ích trình duyệt `Urban VPN Proxy`, thêm `errorHandler` lọc lỗi extension và viết CSS co giãn tỷ lệ `9:16` trong `docs/`. | Tự test trên nhiều màn hình (10 inch 2K, 24 inch 2K, laptop 14 inch Full HD) để phát hiện lỗi lẹm khung do Windows Scale 125%/150%, tự đẩy bản sửa và kiểm tra lại trên trình duyệt. |
| Tạo WebGL Template lâu dài (`Responsive9x16`) | Antigravity | Chuyển `index.html` và `style.css` đã sửa thành template trong `Assets/WebGLTemplates/Responsive9x16/` có biến thay thế `{{{ ... }}}`. | Phát hiện IDE báo lỗi đỏ ở dòng `{{{ JSON.stringify(...) }}}` (bị tự định dạng tách thành `{ { {`), yêu cầu đổi sang chuỗi `"{{{ ... }}}"` rồi tự chọn template `Responsive9x16` trong Project Settings. |
| Cấu hình `.gitignore` & rà soát Git | Antigravity | Rà soát kho lưu trữ và bổ sung quy tắc chặn tệp tạm Unity 6 (`/.utmp/`), thư mục debug build và tệp nhạy cảm (`*.ulf`, `.env`, ...). | Tự kiểm tra lại danh sách tệp trong commit sau khi chạy `git add .` để đảm bảo không đẩy nhầm tệp rác lên GitHub. |
