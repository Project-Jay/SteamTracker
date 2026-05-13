# 🎮 Steam Library Tracker

> **Steam 라이브러리 분석기** — WPF 기반 데스크탑 앱

![Platform](https://img.shields.io/badge/Platform-Windows-blue)
![Framework](https://img.shields.io/badge/.NET-9.0%20WPF-512BD4)
![Language](https://img.shields.io/badge/Language-C%23-239120)
![API](https://img.shields.io/badge/API-Steam%20Web%20API-000000)

---

## 📱 소개

Steam Library Tracker는 Steam Web API를 활용한 게임 라이브러리 분석 데스크탑 앱입니다.
보유 게임 플레이타임 분석, 장르별 통계, 개인화 게임 추천까지 한 화면에서 제공합니다.

---

## ✨ 주요 기능

| 기능 | 설명 |
|------|------|
| 🔍 **Steam ID 검색** | Steam ID 또는 커스텀 URL로 프로필 조회 |
| 🎮 **게임 라이브러리** | 보유 게임 전체 목록 + 아이콘 + 플레이타임 |
| ⏱️ **플레이타임 TOP 10** | ProgressBar 바 차트로 시각화 |
| 🏷️ **장르별 통계** | 장르 필터링 + 장르별 총 플레이타임 |
| 🎯 **장르 기반 게임 추천** | 보유하지 않은 인기 게임 추천 (Steam Spy API) |
| 💰 **위시리스트** | 위시리스트 게임 목록 + 할인 감지 |
| 💾 **SQLite 스냅샷** | 플레이타임 이력 로컬 저장 |
| 📊 **Excel 내보내기** | 게임 목록 Excel(.xlsx) 파일로 저장 |

---

## 🛠️ 기술 스택

| 분류 | 기술 |
|------|------|
| Framework | WPF / .NET 9 |
| Language | C# / XAML |
| Architecture | MVVM (INotifyPropertyChanged) |
| API | Steam Web API, Steam Store API, Steam Spy API |
| Database | SQLite (Microsoft.Data.Sqlite) |
| Excel | ClosedXML |
| HTTP | HttpClient / System.Text.Json |

---

## 📁 프로젝트 구조

```
SteamTracker/
├── Converters/
│   └── Converters.cs          # NullToVisibility, BoolToVisibility
├── Helpers/
│   └── Constants.cs           # API Key, 설정값
├── Models/
│   └── SteamModels.cs         # Player, Game, Wishlist, GenreStat, Recommend, Snapshot
├── Services/
│   ├── SteamApiService.cs     # Steam API 호출 로직
│   └── DatabaseService.cs     # SQLite DB 관리
├── ViewModels/
│   └── MainViewModel.cs       # 메인 뷰모델 + RelayCommand
└── Views/
    └── MainWindow.xaml        # 메인 UI
```

---

## 🚀 시작하기

### 사전 요구사항

- Visual Studio 2022
- .NET 9 SDK
- [Steam Web API Key](https://steamcommunity.com/dev/apikey)

### 설치 방법

**1. 레포지토리 클론**
```bash
git clone https://github.com/Project-Jay/SteamTracker.git
```

**2. API Key 설정**

`Helpers/Constants.cs` 에서 API 키 입력:

```csharp
public static class Constants
{
    public const string SteamApiKey = "YOUR_STEAM_API_KEY";
}
```

**3. NuGet 패키지 복원 후 빌드 & 실행**
```bash
dotnet restore
dotnet run
```

---

## 🔍 검색 방법

Steam ID 또는 커스텀 URL 두 가지 방식으로 검색 가능해요.

```
Steam ID:    76561198xxxxxxxxx
커스텀 URL:  jjo2842
```

**커스텀 URL 확인 방법:**
Steam 프로필 주소 `https://steamcommunity.com/id/[커스텀URL]/` 에서 확인

---

## ⚙️ API 사용 현황

| API | 용도 |
|-----|------|
| `ISteamUser/GetPlayerSummaries` | 플레이어 정보 조회 |
| `ISteamUser/ResolveVanityURL` | 커스텀 URL → Steam ID 변환 |
| `IPlayerService/GetOwnedGames` | 보유 게임 라이브러리 조회 |
| `Steam Store API/appdetails` | 게임 장르 정보 조회 |
| `Steam Store API/wishlist` | 위시리스트 조회 |
| `Steam Spy API/genre` | 장르 기반 인기 게임 추천 |

---

## 🔧 트러블슈팅

| 문제 | 원인 | 해결 |
|------|------|------|
| 검색 결과 없음 | 닉네임 직접 검색 불가 | Steam ID 또는 커스텀 URL 사용 |
| 위시리스트 비어있음 | Steam 위시리스트 비공개 | Steam → 개인정보 → 위시리스트 공개 설정 |
| 장르 필터 작동 안 함 | 장르 분석 시간 소요 | 검색 완료 후 장르 탭 클릭 |
| SQL 연결 오류 | SQL Server 미설치 | SQLite로 전환 (현재 버전 적용) |

---

## 📋 개발 예정

- [ ] 최근 플레이 게임 하이라이트
- [ ] 친구 라이브러리 비교
- [ ] 플레이타임 월별 그래프
- [ ] 다크/라이트 테마 전환

---

## 👨‍💻 개발자

**Project-Jay** · [GitHub](https://github.com/Project-Jay)
