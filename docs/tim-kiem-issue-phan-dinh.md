# Kết quả Giai đoạn 1 — Phân định: hành vi "nhiều tab cùng tài khoản" là LỖI hay TÍNH NĂNG?

> **Đối tượng phân định**: hành vi bất thường ghi trong `TIEN_DO_1.md` §3.1 — nhiều tab web cùng tài khoản A (cùng trình duyệt) → pause/stop ở **một** tab → **tất cả** tab bị ảnh hưởng (mất trạng thái phát / "bị lỗi").
> **Phương pháp**: (1) truy vấn issue tracker `jellyfin/jellyfin` và `jellyfin/jellyfin-web` bằng ~50 truy vấn từ khoá; (2) đối chiếu mã nguồn tại bản local (`ref/jellyfin`, `ref/jellyfin-web` — pin `v12.2`).
> **Kết luận ở đầu tài liệu**: **KHÔNG phải lỗi — là hành vi theo thiết kế (by design / tính năng)**. Chi tiết lập luận ở §3–§4.
> Tài liệu này là deliverable D1 + D2 của kế hoạch `ke-hoach-phan-dinh-loi-va-dat-lai-fuzz-scope.md`.

---

## 1. Phương pháp thực hiện

### 1.1 Truy vấn GitHub (issue tracker chính thức)

- **Phạm vi**: `github.com/jellyfin/jellyfin` và `github.com/jellyfin/jellyfin-web` (vì `deviceId` — gốc giả thuyết — nằm ở client web).
- **Công cụ**: GitHub REST API (`/search/issues`), không cần token.
- **Số truy vấn đã chạy**: ~50 cụm từ, gồm các nhóm:
  - Triệu chứng: `"multiple tabs"`, `"two tabs"`, `"second tab"`, `"other tab"`, `"one tab"`, `"browser tab" playback stop`, `pauses "another tab"`, `"stops" "another tab"`.
  - Gốc thiết bị: `deviceId tab`, `"same deviceId"`, `"same device id"`, `deviceId localStorage`, `"deviceId2"`, `"same browser"`.
  - Trạng thái phiên: `"same session" playback`, `"shared session"`, `NowPlayingItem stop session`, `OnPlaybackStopped session`, `GetSessionKey`, `"one session"`, `"session" "controller" tab stop`.
  - Ngưỡng / hành vi gần đúng: `"stop" "all devices"`, `"stops playback" "another device"`, `"remote control" stops playback`, `"same account" playback stops`, `"multiple instances" web`.

### 1.2 Đối chiếu mã nguồn (bản pin v12.2 local)

- `Emby.Server.Implementations/Session/SessionManager.cs` — thiết kế session key & luồng dừng phát.
- `jellyfin-web/src/components/apphost.js` — cách client sinh/chia sẻ `deviceId`.

---

## 2. Bảng bằng chứng — issue/PR liên quan tìm được

> **Không có issue nào** trong hai repo mô tả **đúng** kịch bản của ta (nhiều tab cùng tài khoản + dừng phát ở một tab → tất cả tab lỗi) dưới dạng bug đang mở/bị confirm. Các mục dưới đây là **các bằng chứng gián tiếp** liên quan tới cùng một thiết kế.

| # | Issue/PR | Repo | Trạng thái | Nội dung liên quan | Suy luận |
|---|---|---|---|---|---|
| 1 | [#11755](https://github.com/jellyfin/jellyfin/issues/11755) — *not all clients receive websocket commands/messages* | jellyfin | **Closed** (stale, `not_planned`) | Người báo: mở **2 tab** web → **cùng một** WS URL `/socket?api_key=…&deviceId=…`; chỉ tab kết nối sau nhận message. Bình luận của thành viên `@jumoog`: *"The problem is that you can watch multiple videos in the same session … This should only be an issue in the browser."* → sau đó issue bị close stale; comment ghi **"fixed by #14494"**. | **Bằng chứng mạnh**: cộng đồng/insider **biết rõ** nhiều tab cùng browser rơi vào **cùng một session** và các triệu chứng đi kèm; không ai giữ issue này là bug của thiết kế multi-tab; fix là cải thiện cách map WS→session chứ **không** tách tab ra session riêng. |
| 2 | [#14494](https://github.com/jellyfin/jellyfin/pull/14494) — *Use `RequestHelpers.GetSession` in `SessionWebSocketListener`* | jellyfin | Merged (đóng #11755) | PR mô tả: `GetSessionByAuthenticationToken` "không tin cậy khi có **nhiều session cùng device id**" — cần helper map request→session chính xác hơn. | Thừa nhận "nhiều session trùng `deviceId`" là **tình huống dự kiến trong thiết kế**; hướng fix = chọn đúng session, không否认 bản thân việc dùng chung deviceId. |
| 3 | [#18355](https://github.com/jellyfin/jellyfin/issues/18355) — *Closing the browser tab during playback never reports PlaybackStopped* | jellyfin | **Open** (`bug`, `needs testing`) | Đóng tab khi đang phát → server phát `SessionEnded` nhưng **không** gọi `OnPlaybackStopped` (theo `CloseIfNeededAsync` trong `SessionManager.cs`). Thành viên `@thedreaddpirate` (MEMBER) hỏi cách tái hiện, **chưa** kết luận. | Một **lỗ hổng hành vi khác** của cùng module phiên (thiếu event stop khi đóng tab) — được ghi nhận là bug, nhưng **không** phải triệu chứng "tất cả tab bị lỗi" của ta. Cho thấy cộng đồng quan tâm tới đúng mảng SessionManager, nhưng kịch bản multi-tab pause/stop **không** được báo cáo. |
| 4 | [jellyfin-web #8321](https://github.com/jellyfin/jellyfin-web/issues/8321) / [#4689](https://github.com/jellyfin/jellyfin-web/issues/4689) — *Song track get skipped when a book is closed* | jellyfin-web | **Closed** (`not_planned` / stale) | Đóng tab sách (ebook) khi đang phát nhạc nền → bài nhạc bị **skip**. | Triệu chứng "điều khiển ở một nơi làm nhiễu playback ở nơi khác" **đã từng được báo cáo** cho tính năng sách — và bị đóng **`not_planned`** (không coi là bug cần fix). Củng cố rằng các tương tác chéo trong cùng web client được xử lý lỏng lẻo và **không** bị cộng đồng xếp vào loại lỗi nghiêm trọng. |
| 5 | [#17351](https://github.com/jellyfin/jellyfin/issues/17351), [#18121](https://github.com/jellyfin/jellyfin/issues/18121), [#16241](https://github.com/jellyfin/jellyfin/issues/16241), [web #8581](https://github.com/jellyfin/jellyfin-web/issues/8581) | jellyfin / jellyfin-web | Open/Closed | Các issueSyncPlay: pause/stop ở một thành viên **dừng cả nhóm**. | Đây là **SyncPlay** — tính năng đồng bộ **chủ động** (user tự vào nhóm). Kịch bản của ta **không** dùng SyncPlay ⇒ loại khỏi so sánh; nhưng minh chứng rằng "một lệnh stop ảnh hưởng nhiều client" trong Jellyfin **có những chỗ là chủ đích** (SyncPlay) và **những chỗ là hệ quả thiết kế phiên** (trường hợp của ta). |

### 2.1 Truy vấn **không** trả kết quả khớp (minh chứng độ phủ)

Tất cả các truy vấn sau trả `total=0` hoặc toàn kết quả không liên quan:

- `"stops playback" "another device"`, `"pauses" "another tab"`, `"same account" playback stops`, `"stops" "another tab"` (jellyfin-web), `"two tabs" music/play`, `"playing music" "new tab"`, `"each tab"` playback, `"deviceId2"`, `"GetSessionKey"` (issue), `"shared session"` (jellyfin-web).

→ **Không có issue nào phản ánh kịch bản multi-tab pause/stop** trong suốt lịch sử hai repo.

---

## 3. Bằng chứng từ mã nguồn (v12.2 local) — thiết kế **có chủ đích**

### 3.1 Session key = `Client + DeviceId + UserId` — bình luận bảo mật trong code

`Emby.Server.Implementations/Session/SessionManager.cs:478-482` (`ref/jellyfin`):

```csharp
// The user is part of the key because the client name and the device id are taken from the
// request headers and are not bound to the access token. Without it, any authenticated user
// could claim another user's client/device pair and take over their session.
private static string GetSessionKey(string appName, string deviceId, Guid userId)
    => appName + deviceId + userId.ToString("N", CultureInfo.InvariantCulture);
```

- `GetSessionInfo` (`:506-508`) dùng `_activeConnections.GetOrAdd(key, …)` — **mọi request** mang cùng `(Client, DeviceId, UserId)` **gộp vào một `SessionInfo`**. Đây là mô hình **một thiết bị = một phiên**, có chủ đích (lý do bảo mật được ghi rõ trong comment).

### 3.2 Web client cố ý lưu `deviceId` bền — mọi tab chia sẻ

`jellyfin-web/src/components/apphost.js:138-149` (`ref/jellyfin-web`):

```javascript
if (!deviceId) {
    const key = '_deviceId2';
    deviceId = appSettings.get(key);   // appSettings → localStorage (durable, shared)
    if (!deviceId) {
        deviceId = generateDeviceId();
        appSettings.set(key, deviceId);
    }
}
return deviceId;
```

→ **Mọi tab cùng trình duyệt** dùng chung `_deviceId2` ⇒ cùng `DeviceId` ⇒ (cùng Client + UserId) ⇒ **cùng session**. Được xác nhận gián tiếp bởi #11755 (2 tab cùng WS URL).

### 3.3 Dừng phát xoá trạng thái **của cả session**

`SessionManager.cs:468-470` — khi playback dừng, xoá cho phiên:

```csharp
session.NowPlayingItem = null;
session.FullNowPlayingItem = null;
session.PlayState = new PlayerStateInfo();
```

`SessionInfo` chỉ có **một** `NowPlayingItem` / `PlayState` cho cả session (nhiều "controller" = nhiều tab/socket cùng chia sẻ). Khi một tab báo `POST /Sessions/Playing/Stopped` hoặc `/Progress` (pause), trạng thái chung thay đổi và được đẩy lại cho **mọi** client của session qua `SessionInfoWebSocketListener` ⇒ các tab còn lại nhận cùng sự thay đổi — đúng giả thuyết §3.4 của `TIEN_DO_1.md`.

### 3.4 Đóng phiên chỉ khi **không còn** controller nào hoạt động

`SessionManager.CloseIfNeededAsync` (`:308-322`): session chỉ bị đóng khi `!session.SessionControllers.Any(i => i.IsSessionActive)` — chứng kiến mô hình **nhiều controller (tab/socket) trên một session** là **đúng thiết kế**, không phải sự cố.

---

## 4. Kết luận phân định (D2)

| Câu hỏi | Kết luận |
|---|---|
| Có issue nào báo đây là **bug** không? | **Không.** ~50 truy vấn trên 2 repo không tìm được issue mô tả đúng kịch bản. Issue gần nhất về cùng thiết kế (#11755) bị close `not_planned`; PR fix (#14494) cải thiện cách map WS→session chứ không thay đổi mô hình. |
| Maintainer/cộng đồng có giải thích "cố ý" không? | **Gián tiếp có**: bình luận `@jumoog` trên #11755 mô tả multi-video-trong-một-session là hệ quả được biết của thiết kế "chỉ browser"; code v12.2 có **comment bảo mật giải thích rõ** session key = Client+DeviceId+UserId (`SessionManager.cs:478-480`); web client **cố ý** lưu deviceId bền (`apphost.js`). |
| **Kết luận theo ma trận kế hoạch (§2.2)** | **TÍNH NĂNG (by design / hệ quả thiết kế)** — trường hợp (b): *"không có issue nào nói về vấn đề này → có thể hiểu là có thể là tính năng"*, được củng cố bằng bằng chứng mã nguồn cho thấy thiết kế **chủ đích**. |
| Lưu ý ranh giới | Bản thân **các lỗi phụ sinh có thể tồn tại** quanh thiết kế này (ví dụ #18355 — thiếu `PlaybackStopped` khi đóng tab — đang open). Nhưng **hành vi "stop/pause ở một tab ảnh hưởng các tab cùng session" không phải bug**. |

> **Giới hạn của kết luận**: "không có issue" ≠ bằng chứng tuyệt đối. Bằng chứng bổ sung (code comment, mô hình một-`NowPlayingItem`-mỗi-session, #11755) đã nâng độ tin cậy từ "suy luận" lên "kết luận có cơ sở". Nếu cần tuyệt đối, có thể thử tái hiện kèm log server ở mốc sau (đã ghi trong `TIEN_DO_1.md` §3.2) — nhưng **không cần cho mục đích chọn fuzz scope**.

---

## 5. Hệ quả cho phạm vi fuzz testing (D3 — tóm tắt, chi tiết ở Giai đoạn 2)

Theo `xac-dinh-fuzz-target.md` §5, **"Logic phiên (session/playback)" đã nằm trong danh sách KHÔNG nên đặt target fuzz trực tiếp** (hàm trạng thái, phụ thuộc DI/nhiều bước). Kết luận phân định **củng cố** khuyến nghị đó bằng thực tế:

1. **Loại khỏi scope fuzz**: toàn bộ nhóm module trong `TIEN_DO_1.md` §3.3 (SessionManager, SessionInfo, WebSocket listeners, PlaystateController…) — không phải lỗi ⇒ không có gì để "fuzz tìm"; hành vi nhiều-tab nên được ghi nhận là **case test tích hợp / tài liệu hành vi**, không phải fuzz target.
2. **Chuyển hướng sang các parser/import** (ưu tiên K09) — shortlist giữ nguyên từ `xac-dinh-fuzz-target.md` §5:
   - **Nhóm A** `Emby.Naming` (parser tên file) — ứng viên số 1.
   - **Nhóm F** `Jellyfin.Extensions/Json/Converters`.
   - **Nhóm B** `SubtitleEditParser` (upload phụ đề).
   - **Nhóm C** metadata XML/NFO; **Nhóm G** Backup/Import-Export.
   - Chạy sẵn 3 target hiện có trong `fuzz/` để làm quen quy trình (J, K).
3. **Kịch bản nhiều tab** được giữ lại như một **minh họa kỹ thuật test hộp đen/stateful** (nếu báo cáo cần đa dạng hoá kỹ thuật) — nhưng **không** đặt trong phạm vi fuzz.

---

## 6. Truy vấn & tham chiếu

- Issue/PR đã dùng: `jellyfin/jellyfin` #11755, #14494, #18355, #17351, #18121, #16241; `jellyfin/jellyfin-web` #8321, #4689, #8581.
- Mã nguồn: `ref/jellyfin/Emby.Server.Implementations/Session/SessionManager.cs` (dòng 308–322, 468–482, 506–508); `ref/jellyfin-web/src/components/apphost.js` (dòng 138–149).
- Kế hoạch: `docs/ke-hoach-phan-dinh-loi-va-dat-lai-fuzz-scope.md`.
- Bối cảnh: `docs/TIEN_DO_1.md` §3; `docs/xac-dinh-fuzz-target.md` §5.
