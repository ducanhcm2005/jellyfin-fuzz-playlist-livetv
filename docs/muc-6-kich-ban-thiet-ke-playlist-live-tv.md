# NỘI DUNG ĐIỀN VÀO MỤC 6: KỊCH BẢN VÀ THIẾT KẾ KIỂM THỬ
*(Phần phụ trách cá nhân: Luồng Playlist & Live TV)*

---

## Phần điền vào 6.1 Bảng phân công công việc

| Thành viên | Luồng nghiệp vụ phụ trách | Đối tượng kiểm thử (Fuzz Targets) | Mã nguồn kiểm thử | Kết quả |
|---|---|---|---|---|
| **[Tên của bạn]** | Luồng Playlist & Live TV (Nhóm D & E) | `PlaylistParser.Parse()`, `LiveTvM3uParser.ParseTunerChannels()`, `XmlTvListingsParser.ParsePrograms()` | `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/` | Hoàn thành (16/16 Pass) |

---

## 6.x Kiểm thử Fuzzing cho luồng Playlist & Live TV (Nhóm D & E)
*(Ghi chú: Đổi `6.x` thành `6.2` hoặc `6.3` tùy theo thứ tự luồng trong báo cáo nhóm)*

### 6.x.1 Mục tiêu và Đối tượng kiểm thử (Fuzz Targets)

Trong hệ thống Jellyfin `v12.2`, chức năng nhập danh sách phát (Playlist) và truyền hình trực tiếp (Live TV / EPG) tiếp nhận trực tiếp các tệp tin cấu hình từ người dùng tải lên hoặc từ nhà cung cấp IPTV bên ngoài. Do dữ liệu đầu vào hoàn toàn không đáng tin cậy (untrusted input), bộ phân tích rất dễ gặp lỗi treo CPU, tràn số nguyên, cắt sai chuỗi hoặc tấn công từ chối dịch vụ.

Phạm vi kiểm thử tập trung vào 3 hàm phân tích thuần (stateless parsers) trong `PlaylistAndLiveTvModels.cs`:
- **`PlaylistParser.Parse()`**: Phân tích các định dạng danh sách phát `.m3u` / `.m3u8`, `.pls` và `.xml` (Playlist).
- **`LiveTvM3uParser.ParseTunerChannels()`**: Phân tích danh sách kênh IPTV M3U chứa các thẻ metadata mở rộng (`tvg-id`, `tvg-name`, `group-title`, `tvg-chno`).
- **`XmlTvListingsParser.ParsePrograms()`**: Phân tích tệp lịch phát sóng điện tử (EPG) theo chuẩn quốc tế XMLTV.

### 6.x.2 Luồng dữ liệu và Kiến trúc kiểm thử 2 lớp

**Luồng xử lý dữ liệu cơ bản**:
Tệp tin hoặc chuỗi đầu vào đi qua bước nhận diện định dạng (Format Detection), sau đó được định tuyến vào bộ phân tích tương ứng:
- Nếu là Playlist chuẩn (`.m3u`, `.pls`, `.xml`), hệ thống dùng các biểu thức chính quy (`ExtInfRegex`, `PlsEntryRegex`) hoặc bộ đọc XML để trích xuất danh sách `PlaylistItem`.
- Nếu là IPTV M3U Tuner, hệ thống duyệt từng dòng và sử dụng máy trạng thái (State Machine) theo dõi dấu ngoặc kép (`inQuotes`) để tách cặp thuộc tính `key=value`, ánh xạ thành danh sách `ChannelInfo`.
- Nếu là XMLTV EPG, hệ thống khởi tạo `XmlReader` với các thiết lập bảo mật (`DtdProcessing.Prohibit`, giới hạn kích thước tài liệu) để trích xuất kênh và khung giờ chương trình thành `ListingsProviderInfo`.

**Kiến trúc bộ kiểm thử tự động (2 lớp)**:
- **Lớp 1 — Kiểm thử xác định (`PlaylistAndLiveTvFlowTests.cs`)**: Gồm 15 test cases cố định nhằm xác nhận bộ phân tích hoạt động đúng trên dữ liệu hợp lệ chuẩn, tái hiện các lỗi biên đã biết và kiểm chứng các cơ chế phòng thủ bảo mật.
- **Lớp 2 — Bộ máy Fuzzing tự động (`PlaylistAndLiveTvFuzzerTests.cs`)**: Triển khai Coverage-Guided Mutation Fuzzer thực thi 2.500 vòng lặp đột biến dữ liệu tự động (sử dụng seed cố định `new Random(42)` để đảm bảo khả năng tái lập 100%).

### 6.x.3 Thiết kế Kịch bản kiểm thử chi tiết (Test Scenarios & Test Cases)

Các kịch bản kiểm thử xác định và tự động được thiết kế theo 5 nhóm mục tiêu với tổng cộng 20 kịch bản (tương ứng 16 test methods thực thi trong xUnit):

| Mã kịch bản | Tên kịch bản / Test Case | Nhóm | Đối tượng (Parser) | Đầu vào & Điều kiện kiểm thử | Kết quả mong đợi (Oracle / Invariant) |
|---|---|---|---|---|---|
| **TC01** | Standard M3U Parse | TS-1 Hợp lệ | `PlaylistParser` | Tệp `.m3u` chuẩn có `#EXTM3U` và `#EXTINF` | Trả về đúng danh sách `PlaylistItem`, không ngoại lệ |
| **TC02** | PLS Format Parse | TS-1 Hợp lệ | `PlaylistParser` | Tệp `.pls` có `[playlist]`, `File1=`, `Title1=` | Trích xuất đúng đường dẫn và tiêu đề |
| **TC03** | XML Playlist Parse | TS-1 Hợp lệ | `PlaylistParser` | Tệp `.xml` theo cấu trúc `<Playlist>` | Đọc đúng toàn bộ phần tử media |
| **TC04** | IPTV M3U Tuner Parse | TS-1 Hợp lệ | `LiveTvM3uParser` | M3U chứa `tvg-id`, `tvg-name`, `group-title`, `tvg-chno` | Ánh xạ đúng `ChannelInfo` và `StreamUrl` |
| **TC05** | XMLTV EPG Parse | TS-1 Hợp lệ | `XmlTvListingsParser` | Tệp XMLTV chứa thẻ `<channel>` và `<programme>` | Trích xuất đúng kênh, tên và khung giờ phát sóng |
| **TC06** | Comma-in-Quotes Title | TS-2 Lỗi đã biết | `LiveTvM3uParser` | `#EXTINF:-1 tvg-name="Channel A, B",My Channel, with comma` | Không cắt nhầm dấu phẩy bên trong ngoặc kép |
| **TC07** | ReDoS Vulnerable Input | TS-2 Lỗi đã biết | `PlaylistParser` | Chuỗi lặp dài kích hoạt backtracking (`aaaaa...b`) | Bắt kịp `RegexMatchTimeoutException` trong ≤ 200ms |
| **TC08** | Integer Overflow Duration | TS-2 Lỗi đã biết | `PlaylistParser` | Thời lượng vượt `Int32.MaxValue` (`2147483648`) | Xử lý an toàn bằng `double.TryParse`, không ném `OverflowException` |
| **TC09** | XML Billion Laughs | TS-2 Lỗi đã biết | `XmlTvListingsParser` | Tệp XMLTV chứa khai báo `<!DOCTYPE ... <!ENTITY ...>>` | Chặn xử lý DTD (`DtdProcessing.Prohibit`), không tràn RAM |
| **TC10** | Mixed UTF-8 + Emoji | TS-2 Lỗi đã biết | `PlaylistParser` | Tiêu đề chứa tiếng Việt có dấu, emoji `🔥`, `🇻🇳`, `\uFFFF` | Không làm lỗi mã hóa hoặc sập parser |
| **TC11** | Empty / Comment Only | TS-3 Biên | `PlaylistParser` | Chuỗi rỗng `""`, khoảng trắng hoặc chỉ có dòng `#` | Trả về danh sách rỗng (`Count = 0`), không crash |
| **TC12** | Single Item | TS-3 Biên | `PlaylistParser` | Playlist chỉ có đúng 1 mục hợp lệ | Trả về chính xác 1 phần tử |
| **TC13** | Very Long Title (10KB) | TS-3 Biên | `PlaylistParser` | Tiêu đề dài bất thường (~10KB) | Xử lý bình thường, không tràn bộ nhớ |
| **TC14** | Max Int Duration | TS-3 Biên | `PlaylistParser` | Thời lượng bằng `2147483647` (`Int32.MaxValue`) | Phân tích chính xác giá trị biên |
| **TC15** | Negative & Float Duration | TS-3 Biên | `PlaylistParser` | Thời lượng `-1` (live stream) và số thực `185.75` | Hỗ trợ đúng cả số âm và số thực |
| **TC16** | Null / Empty URL | TS-3 Biên | Tất cả | Đường dẫn stream rỗng `""` | Xử lý an toàn, không ném `NullReferenceException` |
| **TC17** | Path Traversal in URL | TS-4 Bảo mật | `PlaylistParser` | Đường dẫn chứa `../../etc/passwd` | Không thực thi truy cập trái phép hệ thống tệp |
| **TC18** | CRLF Injection | TS-4 Bảo mật | `PlaylistParser` | Tiêu đề chứa ký tự xuống dòng `\r\n` | Không phá vỡ cấu trúc phân tích dòng |
| **TC19** | XML Entity Injection | TS-4 Bảo mật | `XmlTvListingsParser` | Tham chiếu thực thể ngoại (External Entity) | Bị từ chối bởi cấu hình `XmlReaderSettings` |
| **TC20** | Automated Mutation Fuzz | Fuzz Engine | Tất cả | 2.500 biến thể sinh từ 5 seeds với 8 toán tử | 0 unhandled crash, ghi nhận path mới & cảnh báo ReDoS |

### 6.x.4 Thiết kế Bộ sinh dữ liệu đột biến (Fuzzing Engine Design — TC20)

Động cơ Fuzzing được xây dựng theo mô hình **Coverage-Guided Gray-box Fuzzing** gồm 4 thành phần chính:

1. **Tập hạt giống ban đầu (Seed Corpus — 5 mẫu)**:
   Gồm 5 mẫu đại diện hợp lệ cho cả 3 bộ phân tích: Standard M3U (3 tracks), IPTV M3U Tuner (2 channels kèm metadata), PLS (`[playlist]`), XMLTV EPG (2 channels, 2 programmes) và XML Playlist. Trong quá trình chạy, corpus được phép mở rộng động tối đa lên 60 mẫu khi tìm thấy nhánh mới.
2. **Từ điển miền và Giá trị biên (Domain Dictionary & Interesting Values)**:
   - **25 từ khóa đặc thù (Domain Tokens)**: `#EXTM3U`, `#EXTINF:`, `tvg-id=`, `tvg-name=`, `group-title=`, `tvg-chno=`, `#EXTVLCOPT:`, `[playlist]`, `File1=`, `Title1=`, `Length1=`, `<tv>`, `</tv>`, `<channel`, `<programme`, `start=`, `stop=`, `http://`, `https://`, `rtmp://`, `.m3u8`, `.ts`, `.mp3`, `<Playlist>`, `</Playlist>`.
   - **8 giá trị số biên (Interesting Numbers)**: `-1`, `0`, `1`, `100`, `185.75`, `2147483647`, `-2147483648`, `99999999999999999999`.
   - **17 ký tự đặc biệt (Interesting Tokens)**: `\0`, `"`, `,`, `'`, khoảng trắng, `\t`, `\r\n`, `\n`, `=`, `<`, `>`, `/`, `\`, `&`, `🔥`, `🇻🇳`, `\uFFFF`.
3. **8 Toán tử đột biến (Mutation Operators)**:
   - **OP-1 (Token Replacement)**: Thay thế token chuẩn bằng token khác cùng miền.
   - **OP-2 (Dictionary Insertion)**: Chèn ngẫu nhiên từ khóa trong từ điển vào giữa dữ liệu.
   - **OP-3 (Integer Boundary)**: Thay thế giá trị số bằng các số biên gây tràn.
   - **OP-4 (Deletion)**: Xóa ngẫu nhiên từ 1 đến 10 ký tự (giả lập tệp bị cắt cụt).
   - **OP-5 (ReDoS Generation)**: Tạo chuỗi lặp `aaaa...b` (xác suất 10%) để kích hoạt quay lui thảm họa.
   - **OP-6 (Path Traversal)**: Chèn `../` hoặc `..\\` vào trường URL/đường dẫn.
   - **OP-7 (XML Malformed)**: Chèn ký tự làm hỏng cấu trúc thẻ XML (`<progr<amme`).
   - **OP-8 (Havoc)**: Kết hợp ngẫu nhiên từ 2 đến 4 toán tử cùng lúc để tạo đầu vào phức tạp.
4. **Cơ chế phản hồi độ phủ (`pathHash`) và Test Oracles**:
   - **Coverage Proxy**: Sử dụng `pathHash = HashCode.Combine(17, parserMarker, itemCount, titleLength)` để phát hiện khi nào một dữ liệu đột biến kích hoạt nhánh parser hoặc trạng thái đầu ra mới, từ đó nạp lại vào corpus để tiếp tục lai ghép.
   - **3 Test Oracles**: *Safety Oracle* (không được ném ngoại lệ chưa xử lý), *Performance Oracle* (giới hạn 200ms cho biểu thức chính quy để phát hiện ReDoS) và *Correctness Oracle* (đảm bảo tính bất biến: số lượng phần tử không âm, tiêu đề không `null` bất hợp lệ).
