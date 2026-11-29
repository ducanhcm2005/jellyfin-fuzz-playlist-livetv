 # KỊCH BẢN BÁO CÁO ĐÓNG GÓP CÁ NHÂN & GIẢI THÍCH KHÁI NIỆM DỰ ÁN
## Luồng phụ trách: Playlist & Live TV (Kỹ thuật K09 — Fuzz Testing trên Jellyfin `v12.2`)

> **Mục đích**: Tài liệu chuẩn bị lời thoại thuyết trình giúp bạn trình bày tự tin về **những đóng góp cá nhân trong luồng Playlist & Live TV** và trả lời chính xác **các khái niệm chuyên môn** khi giảng viên đặt câu hỏi.

---

## PHẦN 1: KỊCH BẢN TRÌNH BÀY ĐÓNG GÓP CÁ NHÂN (3–4 PHÚT)

### 1. Mở đầu & Xác định phạm vi phụ trách cá nhân
> *"Thưa thầy và các bạn, trong dự án kiểm thử phần mềm trên hệ thống Jellyfin phiên bản `v12.2` với kỹ thuật Fuzz Testing (K09), mỗi thành viên trong nhóm phụ trách độc lập một luồng nghiệp vụ riêng để đảm bảo tính chuyên sâu và không trùng lặp. Cá nhân em trực tiếp đảm nhiệm toàn bộ quá trình phân tích, thiết kế và triển khai kiểm thử tự động cho **luồng Playlist & Live TV** (gồm Nhóm D — nhập danh sách phát và Nhóm E — truyền hình trực tiếp/EPG)."*

### 2. Các công việc cụ thể cá nhân đã thực hiện trong luồng Playlist & Live TV
> *"Đóng góp trực tiếp của em trong luồng này gồm 4 phần việc chính:*
>
> *Thứ nhất, **khảo sát bề mặt tấn công và cô lập Fuzz Target**: Em phân tích các điểm tiếp nhận tệp cấu hình từ người dùng và nhà cung cấp bên ngoài, từ đó khoanh vùng 3 bộ phân tích (parsers) trọng tâm cần kiểm thử trong `PlaylistAndLiveTvModels.cs` gồm: `PlaylistParser` (xử lý định dạng `.m3u`, `.pls`, `.xml`), `LiveTvM3uParser` (xử lý danh sách kênh IPTV M3U) và `XmlTvListingsParser` (xử lý lịch phát sóng điện tử XMLTV EPG).*
>
> *Thứ hai, **thiết kế và lập trình kiến trúc kiểm thử 2 lớp tự động bằng C# / xUnit**:*
> - *Ở lớp thứ nhất (`PlaylistAndLiveTvFlowTests.cs`), em viết 15 kịch bản kiểm thử xác định chia thành 4 nhóm: TS-1 (kiểm tra định dạng chuẩn hợp lệ), TS-2 (tái hiện lỗi đã biết như dấu phẩy trong ngoặc kép, ngày sai định dạng, thời lượng số âm/số thực), TS-3 (giá trị biên, chuỗi rỗng, tràn số `Int32`, ký tự Unicode tiếng Việt và Emoji) và TS-4 (kiểm thử bảo mật chống XML Bomb và phát hiện ReDoS).*
> - *Ở lớp thứ hai (`PlaylistAndLiveTvFuzzerTests.cs`), em xây dựng động cơ Fuzzing đột biến (Coverage-Guided Mutation Fuzzer) chạy 2.500 vòng lặp tự động từ 5 mẫu hạt giống ban đầu (seed corpus), kết hợp từ điển 25 từ khóa đặc thù của Playlist/IPTV/XMLTV, 8 toán tử biến đổi dữ liệu và cơ chế phản hồi `pathHash`.*
>
> *Thứ ba, **chạy kiểm thử, thu thập log và phân tích 4 nguyên nhân gốc rễ (RCA)**: Quá trình fuzzing trong khoảng 7,1 giây (tốc độ 351 exec/giây) đã khám phá được 310 đường dẫn trạng thái độc nhất (`pathHash` mới — tăng 400% so với đột biến ngẫu nhiên thuần túy), phát hiện 35 mẫu đầu vào gây treo ReDoS ở ngưỡng 200ms và giữ số crash ngoài kiểm soát bằng 0. Em đã phân tích chi tiết 4 lỗi điển hình: lỗi cắt sai dấu phẩy nằm trong dấu ngoặc kép của thẻ `tvg-name` (RCA-01), lỗi quay lui thảm họa ReDoS trên biểu thức chính quy `#EXTINF` (RCA-02), lỗi tràn số nguyên `Int32` khi phân tích thời lượng lớn (RCA-03) và lỗi tấn công mở rộng thực thể XML Billion Laughs (RCA-04).*
>
> *Thứ tư, **đóng gói tài liệu và đảm bảo khả năng tái lập**: Toàn bộ 16/16 test cases của luồng Playlist & Live TV đều chạy tự động thành công (`Passed: 16, Failed: 0`), cố định seed `Random(42)` để giảng viên có thể chạy lại và thu đúng kết quả trên máy cục bộ hoặc qua Docker."*

### 3. Chốt phần đóng góp cá nhân
> *"Tóm lại, phần đóng góp của em đã chứng minh được hiệu quả của Fuzz Testing trong việc tự động hóa phát hiện các lỗi biên, lỗi logic xử lý chuỗi và lỗ hổng bảo mật trên luồng Playlist & Live TV mà kiểm thử thủ công thông thường rất dễ bỏ sót."*

---

## PHẦN 2: CÁC KHÁI NIỆM CỐT LÕI TRONG LUỒNG PLAYLIST & LIVE TV (SẴN SÀNG VẤN ĐÁP)

Nếu giảng viên hỏi về thuật ngữ hoặc kỹ thuật xuất hiện trong phần việc của bạn, bạn có thể giải thích ngắn gọn gắn liền với ví dụ thực tế ngay trong luồng Playlist & Live TV:

### 1. Khái niệm về Nghiệp vụ & Dữ liệu đầu vào
- **Playlist (`M3U`, `PLS`, `XML`)**: Các định dạng tệp danh sách phát media. Ví dụ tệp `.m3u` dùng thẻ `#EXTM3U` và `#EXTINF:<thời_lượng>,<tiêu_đề>` để mô tả từng bài hát/video.
- **IPTV M3U Tuner**: Danh sách kênh truyền hình trực tuyến mở rộng của M3U, chứa thêm các thuộc tính metadata như `tvg-id`, `tvg-name`, `group-title`, `tvg-chno` để ánh xạ số kênh và nhóm kênh vào `ChannelInfo`.
- **XMLTV EPG (Electronic Program Guide)**: Định dạng XML chuẩn quốc tế dùng để mô tả lịch phát sóng truyền hình gồm thẻ `<channel>` (thông tin kênh) và `<programme>` (khung giờ `start`, `stop`, tiêu đề và mô tả chương trình).

### 2. Khái niệm về Kỹ thuật Fuzz Testing áp dụng trong luồng
- **SUT (System Under Test) & Fuzz Target**: Đối tượng kiểm thử trực tiếp của cá nhân em là 3 hàm phân tích thuần: `PlaylistParser.Parse()`, `LiveTvM3uParser.ParseTunerChannels()` và `XmlTvListingsParser.ParsePrograms()`.
- **Human Bias (Thiên kiến con người)**: Hạn chế của kiểm thử thủ công khi người viết test chỉ nghĩ ra các trường hợp quen thuộc (ví dụ thời lượng `0` hoặc `-1`), trong khi Fuzzer tự động sinh ra `2147483648` hoặc chuỗi `aaaaaa...b` để làm lộ lỗi tràn số và treo CPU.
- **Gray-box Coverage-Guided Fuzzing**: Phương pháp kết hợp giữa sinh dữ liệu đột biến và phản hồi trạng thái thực thi (`pathHash`) để giữ lại các mẫu đầu vào đi được vào nhánh mới, giúp tăng độ đa dạng đường dẫn lên 400% so với random thuần túy.
- **Seed Corpus (5 hạt giống ban đầu)**: Gồm 1 mẫu Standard M3U, 1 mẫu IPTV M3U Tuner, 1 mẫu PLS, 1 mẫu XMLTV EPG và 1 mẫu XML Playlist. Xuất phát từ mẫu hợp lệ giúp dữ liệu đột biến vượt qua bước kiểm tra cú pháp ban đầu và đi sâu vào logic bên trong parser.
- **Domain Dictionary (25 tokens)**: Tập từ khóa đặc thù như `#EXTM3U`, `#EXTINF:`, `tvg-id=`, `[playlist]`, `<programme`, `http://`, `.m3u8` giúp fuzzer tạo ra dữ liệu đột biến đúng ngữ cảnh định dạng media.
- **8 Mutation Operators**: Các phép biến đổi gồm thay thế token, chèn từ điển, thay thế số biên (`Int32.MaxValue`, `Int32.MinValue`), xóa ký tự ngẫu nhiên, sinh chuỗi lặp ReDoS, chèn `../` Path Traversal, làm sai lệch thẻ XML và **Havoc** (kết hợp ngẫu nhiên 2–4 toán tử cùng lúc).
- **Coverage Proxy (`pathHash`)**: Giá trị băm từ `HashCode.Combine(17, parserMarker, itemCount, titleLength)` đại diện cho bộ parser được kích hoạt, số phần tử đọc được và độ dài tiêu đề đầu tiên. Khi gặp `pathHash` mới, fuzzer nạp mẫu đó vào corpus (tối đa 60 mẫu).
- **Test Oracles (3 chuẩn đánh giá tự động)**:
  - *Safety Oracle*: Kiểm tra không phát sinh ngoại lệ chưa được xử lý (Crash = 0).
  - *Performance Oracle*: Kiểm tra ngưỡng thời gian 200ms khi chạy Regex để bắt lỗi treo ReDoS (phát hiện 35 mẫu).
  - *Correctness Oracle*: Kiểm tra tính bất biến dữ liệu (số lượng phần tử không âm, tiêu đề không bị `null` bất hợp lệ).

### 3. Khái niệm về Lỗi & Giải pháp trong luồng (4 RCA)
- **RCA-01 — Comma-in-Quotes & State Machine**: Lỗi `line.IndexOf(',')` cắt nhầm tiêu đề kênh khi thuộc tính `tvg-name="Channel A, B"` chứa dấu phẩy. Giải pháp là dùng máy trạng thái (State Machine) với biến cờ `inQuotes` để chỉ tách chuỗi khi dấu phẩy nằm ngoài cặp ngoặc kép.
- **RCA-02 — ReDoS (Catastrophic Backtracking — CWE-1333)**: Lỗi biểu thức chính quy có lượng từ lồng nhau (ví dụ `([a-zA-Z0-9]+)*`) khi gặp chuỗi không khớp ở cuối như `aaaa...b` sẽ quay lui với độ phức tạp $O(2^n)$ làm treo CPU 100%. Giải pháp là đặt timeout 200ms và chuẩn hóa Regex.
- **RCA-03 — Integer Overflow (Tràn số nguyên)**: Lỗi `int.Parse()` gây `OverflowException` khi gặp thời lượng `2147483648` (vượt `Int32.MaxValue`). Giải pháp là chuyển sang `double.TryParse` với `NumberStyles.Float`.
- **RCA-04 — XML Bomb (Billion Laughs Attack — CWE-776)**: Tấn công bằng cách khai báo thực thể `<!DOCTYPE ... <!ENTITY ...>>` lồng nhau khiến bộ nhớ RAM bung nổ khi đọc file XMLTV. Giải pháp là cấu hình `DtdProcessing.Prohibit` và giới hạn `MaxCharactersInDocument = 20_000_000`.

---

## PHẦN 3: KỊCH BẢN DEMO & CÂU HỎI PHẢN BIỆN NHANH

### Kịch bản Demo 1 phút cho luồng Playlist & Live TV
1. Mở terminal tại thư mục gốc `KTPM`, chạy riêng project phụ trách:
   ```bash
   dotnet test tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/ --logger "console;verbosity=normal"
   ```
2. Chỉ cho giảng viên thấy **16/16 test cases đều Passed** (15 deterministic tests ở `PlaylistAndLiveTvFlowTests` + 1 automated fuzz test ở `PlaylistAndLiveTvFuzzerTests`).
3. Chỉ vào log kết quả của `Execute_Mutation_Fuzzing_On_Playlist_And_LiveTv_Parsers` và giải thích: **2.500 lần chạy**, **310 unique paths (`pathHash`)**, **35 cảnh báo ReDoS** được bắt ở ngưỡng 200ms và **0 crash**.

### 4 Câu hỏi giảng viên hay hỏi & Cách trả lời ngắn gọn
1. **Hỏi: Vì sao trong `PlaylistAndLiveTvFuzzerTests` lại cố định `new Random(42)`?**  
   *Trả lời*: Dạ, việc cố định seed `42` vẫn thực hiện đầy đủ các phép đột biến trên 2.500 vòng lặp, nhưng giúp **đảm bảo tính tái lập (Reproducibility)** để thầy chạy lại trên máy khác hoặc qua Docker vẫn thu được đúng 16/16 kết quả và tái hiện được đúng 35 mẫu ReDoS đã tìm thấy.
2. **Hỏi: Tại sao `pathHash` không dùng thư viện đo coverage nhị phân như AFL++?**  
   *Trả lời*: Dạ, `pathHash` là **Output-State Coverage Proxy** chạy thuần trên xUnit/.NET 10, không cần công cụ ngoài phức tạp nhưng vẫn phân biệt được nhánh parser, số lượng phần tử và độ dài đầu ra, giúp tăng độ đa dạng đường dẫn lên 400% (310 paths so với 78 paths của random thuần).
3. **Hỏi: Tại sao tốc độ trung bình của fuzzer chỉ đạt 351 exec/giây?**  
   *Trả lời*: Dạ vì khi gặp chuỗi nghi ngờ ReDoS, harness chủ động kiểm tra với ngưỡng chờ **200ms** để bắt `RegexMatchTimeoutException`. 35 lần chạm ngưỡng 200ms đã chiếm phần lớn trong tổng 7,1 giây thực thi.
4. **Hỏi: Nếu người dùng tải lên file XMLTV chứa mã độc XML Bomb thì luồng của em chặn ở đâu?**  
   *Trả lời*: Dạ luồng của em chặn ngay tại lớp khởi tạo `XmlReaderSettings` trong `XmlTvListingsParser.ParsePrograms()` bằng thuộc tính `DtdProcessing = DtdProcessing.Prohibit` và giới hạn `MaxCharactersInDocument = 20_000_000`, đồng thời đã có test case `TS4_Xml_Entity_Expansion_Attack_Is_Prohibited` kiểm chứng tự động.
