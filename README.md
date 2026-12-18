# LA-316376_Builder_TranQuocTuan

Đây là bản em dựng lại cơ chế chính của game **Maze Out! – Tap Puzzle** bằng Unity (WebGL), gồm 5 màn chơi tăng dần độ khó, dữ liệu màn tách ra JSON và có sẵn bộ solver BFS để kiểm tra xem màn có giải được không.

- **Engine:** Unity 6 (6000.3.21f1)
- **Link chơi thử:** https://tranqtuan2206.github.io/LA-316376_Builder_TranQuocTuan/
- **AI log:** [AI_Log.md](AI_Log.md)
- **Video demo:** https://drive.google.com/drive/folders/1Y8XYS-We34MqhqnMI1CNagn3XBRNSJo6

---

### 1. Bạn chọn game nào, và vì sao?

Em chọn **Maze Out! – Tap Puzzle**. Sau khi tải cả 3 game về chơi thử thì em thấy game này luật khá gọn: chỉ cần chạm vào mũi tên có đường thẳng phía trước trống để nó thoát ra khỏi lưới.

Lý do chính em chọn game này cho bài 72 giờ là nó không bị nặng về đồ họa 3D hay vật lý, nên em có thể dồn thời gian vào những yếu tố quan trọng hơn như làm cảm giác bấm mượt mà, tách dữ liệu màn ra JSON sạch sẽ và viết thêm bộ công cụ kiểm chứng màn chơi bằng giải thuật BFS.

---

### 2. Bạn làm được gì, chưa làm được gì?

**Phần em đã làm được:**
- **Cơ chế chính:** Chạm mũi tên thì quét tia thẳng từ đầu mũi tên, bao gồm cả trường hợp tự chặn thân. Đường trống thì mũi tên trượt theo thân rồi bay ra. Bị chặn thì bật lại và mất 1 tim. Thua khi hết 3 tim hoặc hết giờ, đồng hồ chạy khi chạm mũi tên đầu tiên. Có nút chơi lại, menu chọn màn, hỗ trợ chuột và cảm ứng.
- **Điều khiển:** Logic (`BoardState`) tách khỏi animation (`ArrowView`), ô được giải phóng ngay khi chạm hợp lệ nên bấm liên tiếp nhiều mũi tên không bị khựng.
- **Dữ liệu tách khỏi code:** 5 màn là 5 file JSON trong `Assets/Resources/Levels/`. Thêm `level_06.json` là game tự nạp và hiện nút chọn màn, không cần sửa code.
- **Công cụ kiểm tra màn:** `LevelValidator` bắt lỗi hình học như trùng ô, ngoài lưới, đứt đoạn. `BfsSolver` mô phỏng theo đợt để biết màn giải được hay không và đo độ sâu chuỗi phụ thuộc, kèm BFS bitmask để dựng thứ tự giải. Khi nạp màn mới, nếu màn không giải được, game bỏ qua màn đó và báo lỗi đỏ trong Console. Nút **Auto-Solve** trong game dùng để test nhanh.
- **Bản chơi:** Build WebGL khung dọc tỷ lệ 9:16 trong `docs/` để chơi trực tiếp trên trình duyệt.

**Phần em chưa làm được:**
- Chưa làm các hiệu ứng âm thanh SFX, VFX và nhạc nền nên cảm giác chơi vẫn hơi tĩnh.
- Lúc chạm trúng mũi tên bị chặn, mũi tên mới chỉ nhích ngắn tại chỗ rồi nháy đỏ chứ chưa trượt tới đụng sát vào mũi tên đang chắn ở xa. Ở mấy màn lưới lớn, người chơi đôi khi phải nhìn kỹ lại mới thấy cái nào đang chặn mình.
- Chưa có các tính năng mở rộng như bản gốc: booster (gợi ý 1 bước, đóng băng thời gian), hay kéo/zoom bàn chơi cho màn hình điện thoại nhỏ.
- Mới chỉ dừng lại ở việc làm công cụ kiểm tra màn tạo tay, chưa làm tool tự sinh màn ngẫu nhiên theo độ khó.

---

### 3. Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?

| Thông số | Màn 1 | Màn 2 | Màn 3 | Màn 4 | Màn 5 |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Lưới | 6×6 | 7×7 | 8×8 | 9×9 | 11×11 |
| Số mũi tên | 4 | 6 | 9 | 12 | 18 |
| Tỷ lệ lấp đầy | 36,1% | 59,2% | 76,6% | 87,7% | 87,6% |
| Tổng số khúc cua | 1 | 5 | 9 | 19 | 29 |
| Độ sâu phụ thuộc | 2 đợt | 3 đợt | 5 đợt | 8 đợt | 14 đợt |
| Thời gian | 60 giây | 75 giây | 90 giây | 105 giây | 120 giây |

Ở **Màn 1** rất thoáng, tỷ lệ mũi tên chỉ phủ 36,1%, có đúng 4 mũi tên và 3 cái trong số đó bấm là ra ngay, chỉ để lại 1 chỗ chặn đơn giản cho người mới nhìn là hiểu luật ngay.

Sang tới **Màn 5**, có 18 mũi tên nằm sát nhau và có tới 29 khúc cua nên nhìn rối hơn hẳn. Hơn nữa còn có **độ sâu chuỗi phụ thuộc tăng lên 14 đợt**: sau 3 mũi tên mở đầu thì gần như mỗi lượt chỉ gỡ được 1–2 mũi tên tiếp theo trong một chuỗi dài. Nếu người chơi không dò ngược đường chặn từ ngoài vào trong mà bấm thử bừa thì rất dễ mất hết 3 tim.

Cách em tăng độ khó qua 5 màn:
1. **Màn 1 (`First Steps`):** Chủ yếu mũi tên ngắn, thẳng để người chơi làm quen luật thoát và hiểu thế nào là bị chặn.
2. **Màn 2 (`Corner Turns`):** Thêm các mũi tên bẻ góc chữ L để tập nhìn đúng hướng đầu mũi tên thay vì bị đánh lừa theo hướng thân mũi tên.
3. **Màn 3 (`U-Turn Alley`):** Cho xuất hiện mũi tên mới, gập 2 khúc dạng chữ U/Z móc vào nhau, độ sâu tăng lên 5 đợt.
4. **Màn 4 (`Tight Quarters`):** Nén bàn chơi dày lên gần 88% và kéo dài chuỗi mở khóa tuần tự ở nửa sau màn.
5. **Màn 5 (`The Labyrinth`):** Gom hết các kiểu trên vào lưới 11×11 chật hẹp, nhiều hướng dễ nhìn nhầm và chuỗi phụ thuộc sâu 14 đợt dưới giới hạn 3 mạng.

---

### 4. Nếu có thêm 1 tuần, bạn làm gì trước tiên?

- **Cảm giác va chạm và thêm âm thanh trước:** Đây là chỗ em thấy cải thiện trải nghiệm rõ nhất cho người chơi. Em sẽ tận dụng luôn `blockerCell` và `blockerArrow` có sẵn trong `BoardState` để mũi tên bị chặn trượt tới sát chỗ va chạm rồi mới bật ngược lại, kèm nháy sáng ngay mũi tên đang chắn. Sau đó gắn thêm SFX cho bấm, va chạm, thắng, thua, mất tim.
- **Tool vẽ màn và sinh màn:** Hiện phải chỉnh tọa độ trong JSON bằng tay, tốn công và dễ nhầm. Em muốn làm một cửa sổ Editor cho click vẽ mũi tên trực tiếp trên lưới, hiện luôn kết quả solver bên cạnh rồi xuất ra JSON. Sau đó sẽ viết thêm thuật toán sinh màn ngược (đặt mũi tên từ cuối về đầu) để tạo nhanh nhiều màn mà chắc chắn giải được.
- **Nút Hint và mở rộng:** Đổi nút Auto-Solve hiện tại hoặc tách thêm nút Hint để chỉ gợi ý 1 mũi tên đi được thay vì giải hộ hết màn. Sau đó thêm dần 1–2 yếu tố mới như ô tường chắn cố định, lưu thời gian nhanh nhất từng màn và hỗ trợ kéo/zoom trên màn hình nhỏ.
- **Kiểm thử lại:** Test cảm ứng kỹ hơn trên nhiều thiết bị thật và viết thêm bộ unit test cho các phần `Core` để về sau sửa luật không làm hỏng những màn cũ.

---
