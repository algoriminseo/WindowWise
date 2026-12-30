# WindowWise 개인정보 처리방침 / Privacy Policy

최종 업데이트 / Last updated: 2026-12-30

---

## 한국어

WindowWise는 사용자의 개인정보와 로컬 데이터를 소중하게 다룹니다. 이 문서는 WindowWise 데스크톱 앱이 어떤 데이터를 처리하고, 어디에 저장하며, 언제 외부 서버와 통신하는지 설명합니다.

### 1. 기기 내 로컬 저장 데이터

다음 데이터는 사용자의 Windows PC에만 저장되며, 별도의 클라우드 서버나 제3자에게 자동으로 전송되지 않습니다.

- **저장 위치**: `%LOCALAPPDATA%\WindowWise\`
- **Smart Clipboard 기록 및 카테고리**: `windowwise.db` (SQLite)
  - 복사한 텍스트·링크, 복사 시각, 즐겨찾기, 카테고리, 출처 앱 이름(확인 가능한 경우 원본 URL), 민감정보 감지 상태
- **Window Audio Manager 프리셋**: `windowwise.db` (SQLite)
  - 프리셋 이름, 기본 출력 장치 ID, 장치별 볼륨 및 장치 이름
- **Download Manager 규칙**: `download-rules.json`
- **앱 설정**: `language.json`(표시 언어), `account-preferences.json`(오디오 장치 알림 설정)

민감정보 감지 기능은 외부 API를 호출하지 않고 기기 내부에서만 동작합니다.

### 2. WindowWise Drop (파일 공유) 및 로그인

- **로컬 네트워크(LAN) 공유**: 같은 네트워크에 있는 기기 간에 직접 전송되며 외부 서버를 거치지 않습니다.
- **원격 공유 및 로그인**: 원격 파일 공유 기능을 사용할 때만 사용자가 직접 **Auth0**를 통해 로그인합니다.
  - 세션 인증과 계정 표시에 필요한 최소 정보(사용자 ID, 이메일, 표시 이름)만 읽어옵니다.
  - 액세스 토큰과 ID 토큰은 앱이 실행되는 동안 메모리에서만 유지되며, 로컬 DB나 파일에 영구 저장하지 않습니다.
- **시그널링 및 TURN 중계 서버 (`drop.datbl.com`)**:
  - 두 기기 간 P2P(WebRTC) 연결을 수립하거나 직접 연결이 어려울 때 중계하기 위해서만 사용됩니다.
  - 공유하는 파일은 서버에 영구 저장되지 않습니다.

### 3. 데이터 보관 및 삭제

- 앱 내 기능으로 클립보드 기록, 카테고리, 오디오 프리셋, 다운로드 규칙을 개별 또는 전체 삭제할 수 있습니다.
- `%LOCALAPPDATA%\WindowWise\` 폴더를 삭제하거나 앱(Microsoft Store 설치 패키지 포함)을 제거하면 로컬 데이터가 삭제됩니다.

### 4. 문의

개인정보 처리와 관련한 문의는 GitHub Issues를 통해 남겨주세요.
- https://github.com/algoriminseo/WindowWise/issues

---

## English

WindowWise respects your privacy and keeps your desktop data on your device. This policy explains what data the WindowWise desktop app processes, where it is stored, and when it communicates with external services.

### 1. Local On-Device Storage

The following data is stored solely on your Windows PC and is not automatically uploaded to any cloud service or third party:

- **Storage location**: `%LOCALAPPDATA%\WindowWise\`
- **Smart Clipboard history and categories**: `windowwise.db` (SQLite)
  - Copied text and links, timestamps, favorites, categories, source app name (and source URL when available), and sensitive-content review state
- **Window Audio Manager presets**: `windowwise.db` (SQLite)
  - Preset names, default output device ID, saved device names, and volume levels
- **Download Manager rules**: `download-rules.json`
- **App preferences**: `language.json` (display language) and `account-preferences.json` (audio device alert setting)

Sensitive clipboard detection runs entirely locally on your device without calling external APIs.

### 2. WindowWise Drop (File Sharing) & Sign-In

- **Local network (LAN) sharing**: Transfers occur directly between devices on the same local network without passing through an external server.
- **Remote sharing and sign-in**: Sign-in via **Auth0** is only requested when you choose to use remote file sharing.
  - WindowWise reads only the basic profile information needed to authenticate and display your session (user ID, email address, and display name).
  - Access and ID tokens are held in memory while the app is running and are not persisted to the local database or disk.
- **Signaling and TURN relay (`drop.datbl.com`)**:
  - Used solely to establish peer-to-peer (WebRTC) connections or relay traffic when a direct connection cannot be made.
  - Shared files are not permanently stored on the server.

### 3. Data Retention and Deletion

- You can delete clipboard history, categories, audio presets, and download rules directly within the app.
- Deleting `%LOCALAPPDATA%\WindowWise\` or uninstalling WindowWise (including via the Microsoft Store) removes local app data.

### 4. Contact

If you have questions about this privacy policy, please open an issue on GitHub:
- https://github.com/algoriminseo/WindowWise/issues
