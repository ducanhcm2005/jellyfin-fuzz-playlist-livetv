# TỔNG HỢP NỘI DUNG ĐIỀN VÀO BÁO CÁO WORD — NHÓM D/E (PLAYLIST & LIVE TV)

> **Hướng dẫn sử dụng**: Mở song song file Word báo cáo của nhóm, nhấn `Ctrl + F` tìm từng mã `{{DE-xx}}` hoặc tên bảng tương ứng bên dưới rồi copy nội dung dán vào. Các số liệu đã được đối chiếu trực tiếp từ mã nguồn và log chạy thực tế tại [latest-run.log](file:///c:/Users/admin/Desktop/kKTPM/KTPM/tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/logs/latest-run.log).

---

## 1. Mục 3.4 — Bảng 10 (Luồng dữ liệu của bốn bề mặt input)

* **`{{DE-01: oracle riêng}}`**:
  O1–O4 (không crash, không exception rò rỉ, timeout Regex ≤ 200 ms, không phình RAM bởi XML bomb) và O5 (parse đúng thuộc tính có dấu phẩy trong ngoặc kép, bỏ qua dòng hỏng giữ nguyên dòng hợp lệ).

---

## 2. Mục 4.6 — Bảng 13 (Ma trận kịch bản và truy vết)

* **`{{DE-02}}`**:
  TS-1…TS-4 & TC20 (16 test xUnit tương ứng 20 kịch bản thiết kế)

* **`{{DE-03}}`**:
  O1–O5 (200 ms ReDoS, `pathHash` coverage proxy, fault-tolerance)

* **`{{DE-04}}`**:
  RCA-01…RCA-04 (đã tái hiện & kiểm chứng bản vá trên parser độc lập; 35 hang/ReDoS trong fuzzer)

---

## 3. Mục 5.4 — Bảng 17 (Thiết kế kiểm thử của Nhóm D/E)

* **`{{DE-06: đường dẫn seed/dictionary}}`** *(Hàng Corpus)*:
  Khai báo in-memory tại `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/PlaylistAndLiveTvFuzzerTests.cs`: `seedCorpus` (dòng 30–68, 5 mẫu), `dictionary` (dòng 71–77, 25 tokens), `interestingNumbers` (dòng 79–82, 8 số biên) và `interestingTokens` (dòng 84–87, 17 ký tự đặc biệt).

* **`{{DE-08: project/đường dẫn harness + lệnh chạy}}`** *(Hàng Harness)*:
  Project `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/Jellyfin.Tests.TestingPlaylistAndLiveTv.csproj` (`net10.0`); Harness `PlaylistAndLiveTvFuzzerTests.cs` (`Execute_Mutation_Fuzzing_On_Playlist_And_LiveTv_Parsers`) gọi 3 parser trong `Parsers/PlaylistAndLiveTvModels.cs`. Lệnh chạy nhanh: `.\tests\Jellyfin.Tests.TestingPlaylistAndLiveTv\run-tests.ps1` (hoặc `dotnet test tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/ --logger "console;verbosity=detailed"`).

* **`{{DE-02}}`** *(Hàng Case)*:
  Thực thi thực tế trên xUnit gồm **16 test cases**: 15 ca xác định trong `PlaylistAndLiveTvFlowTests.cs` (11 `[Fact]` + 4 `[InlineData]` trong `[Theory]`) và 1 `[Fact]` fuzz tự động (`TC20`, 2.500 iterations) trong `PlaylistAndLiveTvFuzzerTests.cs`, bao phủ trọn vẹn 20 kịch bản thiết kế.

* **`{{DE-03}}`** *(Hàng Oracle)*:
  Bổ sung Coverage & Correctness Invariant: tính `pathHash = HashCode.Combine(17, parserMarker, itemCount, titleLength)` và kiểm chứng `newPathsFound > 0`, `hangsFound > 0`, `crashesFound == 0`.

* **Hàng Kết quả chạy sơ bộ** *(sửa số liệu cho khớp log chạy thật)*:
  2.500 lần thực thi, 7.130 ms (~351 exec/s do kiểm tra timeout 200 ms), **192 đường dẫn mới**, 35 hang/ReDoS, 0 crash, **16/16 test pass**. Chi tiết ở 7.5.

* **`{{DE-21: đường dẫn log/artifact hoặc xác nhận số liệu}}`** *(Hàng Trạng thái)*:
  Đã chạy xác minh và xuất log tự động tại `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/logs/latest-run.log` thông qua script `run-tests.ps1`: đạt **16/16 test pass**, **2.500 iterations** trong **7.130 ms (351 exec/s)**, **192 đường dẫn mới**, **35 hang/ReDoS** (ví dụ Iteration `#151`, `#205`, `#239` với payload `"aaaaaaaaaaaaaaaaaaaaaaaaa!"`), **0 crash**.

---

## 4. Mục 5.5 — Bảng 20 (Ma trận test case của Nhóm D/E)

* **Cập nhật ô kết quả kỳ vọng của dòng `TC20`**:
  **192 path mới, 35 hang, 0 crash** *(thay cho 310 path mới)*.

---

## 5. Mục 6.2 — Luồng dữ liệu thay thế

* **`{{DE-09}}`**:
  Nhóm D/E sử dụng 3 luồng dữ liệu parser độc lập: (1) Nạp playlist `.m3u`/`.pls`/`.xml` qua `PlaylistParser.Parse()`; (2) Nạp danh sách kênh IPTV M3U Tuner qua `LiveTvM3uParser.ParseTunerChannels()`; (3) Nạp lịch phát sóng EPG XMLTV qua `XmlTvListingsParser.ParsePrograms()`.

---

## 6. Mục 6.3 — Bảng 23 & Bảng 24 (Mã nguồn test và cách chạy)

* **`{{DE-10}}`** *(Bảng 23 — Các thành phần của bộ test)*:
  - **Thành phần**: `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/Parsers/PlaylistAndLiveTvModels.cs`, `PlaylistAndLiveTvFlowTests.cs`, `PlaylistAndLiveTvFuzzerTests.cs`, `run-tests.ps1`, `logs/latest-run.log`
  - **Vai trò**: 3 parser mô phỏng (Playlist/LiveTV/XMLTV), 15 ca xác định (TS-1…TS-4), Mutation Fuzzer 2.500 lượt (`Random(42)`), script chạy tự động và file log kết quả.

* **`{{DE-11}}`** *(Bảng 24 — Lệnh chạy bộ test)*:
  - **Chạy toàn bộ bộ test D/E + xuất log**: `.\tests\Jellyfin.Tests.TestingPlaylistAndLiveTv\run-tests.ps1`
  - **Chỉ chạy Fuzzer D/E**: `.\tests\Jellyfin.Tests.TestingPlaylistAndLiveTv\run-tests.ps1 -FuzzerOnly`
  - **Chạy bằng Docker (không cần .NET local)**: `.\tests\Jellyfin.Tests.TestingPlaylistAndLiveTv\run-tests.ps1 -Docker`

---

## 7. Mục 6.5 — Bảng 26 (Ca đỏ RED dự kiến)

* **`{{DE-12}}`**:
  Đã xác minh: test `TS4_ReDoS_Catastrophic_Backtracking_In_Attribute_Parsing_Detection` (198 ms) và `Execute_Mutation_Fuzzing_On_Playlist_And_LiveTv_Parsers` bắt thành công 35 payload ReDoS (`"aaaaaaaaaaaaaaaaaaaaaaaaa!"`) qua `RegexMatchTimeoutException` ở ngưỡng 200 ms; test `TS3_Int32_Overflow_In_Duration_Handled_Without_Exception` kiểm chứng xử lý tràn số `2147483648` không ném `OverflowException`.

---

## 8. Mục 7.1 — Bảng 27 (Tổng quan kết quả theo nhóm — dòng D/E)

* **Thời gian**: `7.130 ms` (tổng test run: `7,76 giây`)
* **Tín hiệu chính**: `192 path mới, 35 hang, 0 crash, 16/16 test pass`
* **Trạng thái**: `Đã có artifact log (logs/latest-run.log)`

---

## 9. Mục 7.5 — Kết quả Nhóm D/E

* **Đoạn mở đầu Mục 7.5** *(chỉnh số liệu)*:
  Sửa `7.129 ms` thành **`7.130 ms`** (351 exec/s), sửa `310 đường dẫn mới` thành **`192 đường dẫn mới`**.

* **`{{DE-22}}`**:
  Báo cáo thống nhất sử dụng cách đếm **16/16 test cases** theo kết quả thực thi thực tế của dự án `Jellyfin.Tests.TestingPlaylistAndLiveTv` trên xUnit (trong đó 15 test xác định bao phủ trọn vẹn các nhóm TS-1 đến TS-4, và 1 test fuzzing tương ứng TC20).

* **`{{DE-16}}`** *(Bảng 34 — Kết quả kiểm thử xác định của Nhóm D/E)*:
  | Nhóm CA | Số ca | Passed | Failed | Ghi chú |
  |---|---|---|---|---|
  | TS-1 Hợp lệ | 3 | 3 | 0 | Bao phủ 5 kịch bản TC01–TC05 |
  | TS-2 Lỗi đã biết | 3 | 3 | 0 | Bao phủ 5 kịch bản TC06–TC10 |
  | TS-3 Biên & Bất biến | 6 | 6 | 0 | Gồm 2 `[Fact]` + 4 `[InlineData]` (TC11–TC16) |
  | TS-4 Bảo mật | 3 | 3 | 0 | Bao phủ TC17–TC19 |
  | TC20 Fuzz tự động | 1 | 1 | 0 | 2.500 iterations, 192 paths, 35 hangs, 0 crash |
  | **Tổng** | **16** | **16** | **0** | **100% Pass** |

* **Bảng 35 (`{{DE-23}}` → `{{DE-26}}`)**:
  - **`{{DE-23}}` (RCA-01)**: Đã xử lý & kiểm chứng bằng `TS2_TvgAttributes_With_Commas_And_Spaces_Handled_Safely`
  - **`{{DE-24}}` (RCA-02)**: Đã xử lý & kiểm chứng bằng `TS4_ReDoS_Catastrophic_Backtracking_In_Attribute_Parsing_Detection` và 35 cảnh báo trong TC20
  - **`{{DE-25}}` (RCA-03)**: Đã xử lý & kiểm chứng bằng `TS3_Int32_Overflow_In_Duration_Handled_Without_Exception`
  - **`{{DE-26}}` (RCA-04)**: Đã xử lý & kiểm chứng bằng `TS4_Xml_Entity_Expansion_Attack_Is_Prohibited`

* **`{{DE-17: đường dẫn log/artifact cho 2.500 lần chạy}}`**:
  `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/logs/latest-run.log` (sinh tự động khi chạy `run-tests.ps1`, ghi nhận 16/16 test passed, 2.500 iterations trong 7.130 ms, 351 execs/sec, 192 unique paths, 35 hangs, 0 crashes).

---

## 10. Mục 7.6 — Bảng 36 (Bảng lỗi/finding chung — dòng D/E)

* **`{{DE-27}}`**: `RCA-01…RCA-04`
* **Mức**: `Cao (ReDoS/XML Bomb) / Trung (Logic/Overflow)`
* **Có reproducer**: `Có (trong PlaylistAndLiveTvFlowTests.cs & logs/latest-run.log)`
* **Kết luận**: `Đã kiểm chứng bản vá trên parser độc lập; không sửa mã nguồn ref/jellyfin`

---

## 11. Mục 7.7 — Phân tích nguyên nhân (`{{DE-18}}`)

* **`{{DE-18: đối chiếu với source v12.2 để khẳng định các bản vá này đã có hay chưa}}`**:
  Các bộ kiểm thử trong `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/` được thực thi trên lớp parser độc lập `PlaylistAndLiveTvModels.cs` (tái hiện 3 parser và tích hợp sẵn các cơ chế phòng thủ `inQuotes`, `matchTimeout`, `double.TryParse`, `DtdProcessing.Prohibit`); nhóm chưa chỉnh sửa hay đối chiếu trực tiếp từng dòng bản vá trên các class tương ứng trong `ref/jellyfin` v12.2.

---

## 12. Kết luận (Mục 1 & Mục 2 — đồng bộ số liệu D/E)

* Sửa `310 đường dẫn mới` thành **`192 đường dẫn mới`**.
* Cập nhật trạng thái D/E: đã có script chạy độc lập (`run-tests.ps1`) và artifact log đối chiếu (`tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/logs/latest-run.log`) xác nhận **16/16 test pass**.

---

## 13. Phụ lục — Bảng 41 (`{{DE-20}}`)

* **`{{DE-20: thư mục seed playlist/XMLTV, harness, log 2.500 lần chạy và 4 ca RCA}}`**:
  Project kiểm thử: `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/` (gồm `Parsers/PlaylistAndLiveTvModels.cs`, 15 test xác định tại `PlaylistAndLiveTvFlowTests.cs`, Seed/Dictionary inline và Fuzzer 2.500 lần chạy tại `PlaylistAndLiveTvFuzzerTests.cs`, script `run-tests.ps1`); file log kết quả: `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/logs/latest-run.log` (16/16 pass, 192 paths, 35 hangs, 0 crash).
