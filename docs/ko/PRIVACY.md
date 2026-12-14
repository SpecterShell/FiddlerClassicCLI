# 개인정보 보호 안내

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | **한국어** | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## 원격 측정

Fiddler Classic CLI는 원격 측정, 분석 데이터, 사용 지표 또는 충돌 보고서를 수집하지 않습니다.

## 로컬 데이터

Fiddler Classic CLI가 기록하는 모든 파일은 현재 Windows 사용자 프로필 아래의 로컬 머신에만 저장됩니다:

| 경로 | 내용 |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | MCP HTTP 설정, 기본 Bearer 토큰, 명명된 클라이언트 토큰의 SHA-256 해시, 데몬 종료 정책 및 저장된 언어 기본 설정(`Locale`). |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Fiddler 패널에서 사용하는 설치된 CLI 경로 및 버전. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | 설치된 `fiddler-classic-cli.exe`. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | 배포된 `FiddlerClassicCLI.Bridge.dll` 및 `FiddlerClassicCLI.Protocol.dll`. |

내보내기(`sessions export`, `sessions body`, `sessions websocket ... get`), 아카이브(`sessions save`), 규칙 백업(`autoresponder rules save`) 및 진단 보고서(`doctor --output`)는 사용자가 명시적으로 지정한 경로에만 기록됩니다.

## 캡처된 트래픽

캡처된 세션은 사용자가 조회, 내보내기 또는 저장하기 전까지 Fiddler Classic 내부에 머뭅니다.

- Fiddler Classic CLI는 캡처된 헤더, 본문, 쿠키, 토큰 또는 WebSocket 프레임을 가리거나 변경하지 않습니다.
- 백그라운드 데몬은 최소한의 실시간 연결 메타데이터만 메모리에 유지하며 캡처된 URL, 헤더, 토큰 또는 본문을 디스크에 저장하지 않습니다.
- MCP 클라이언트(예: AI 코딩 에이전트)를 연결하면 MCP 도구가 반환하는 세션 메타데이터, 헤더 또는 페이로드 청크가 해당 클라이언트와 그 클라이언트가 사용하는 모델 제공자 또는 서비스와 공유됩니다.

## 네트워크 호출

Fiddler Classic CLI는 자체적으로 백그라운드 네트워크 요청을 보내지 않습니다. 외부 연결은 다음 경우에만 발생합니다:

- `scripts/install.ps1`을 실행하면 GitHub에서 `fiddler-classic-cli.exe`(및 독립 실행 시 지역화된 설치 메시지)를 다운로드합니다. `-SkipSkills`를 전달하지 않으면 `pnpx`, `pnpm`, `npx` 또는 `corepack`으로 서드파티 `skills` CLI를 호출하며, 이 도구는 npm과 GitHub에 접속하고 자체 개인정보 보호 정책을 따릅니다.
- `request send` 또는 `sessions replay`를 실행하면 Fiddler Classic을 통해 사용자가 지정한 대상 URL로 트래픽을 전송합니다.
- 원격 `mcp service` 바인딩을 활성화하면 구성한 인터페이스에 HTTP 리스너가 노출됩니다.
- Fiddler Classic 자체는 별도의 Progress Telerik 제품이며 자체 개인정보 보호 정책과 업데이트 확인을 따릅니다.

## 진단

`doctor --output`은 버전, 기능, 리스너 상태 및 고정 오류 메시지만 담긴 메타데이터 전용 JSON 파일을 생성합니다. 캡처된 트래픽, 토큰, 클라이언트 이름, LAN 주소, 로컬 경로 및 원시 예외 텍스트는 제외됩니다. 공개적으로 공유하기 전에 파일 내용을 검토하세요.

## 데이터 삭제

1. 데몬을 중지하고(`fiddler-classic-cli daemon stop`) 확장을 제거합니다(`fiddler-classic-cli bridge uninstall --yes`).
2. `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`와 `%LOCALAPPDATA%\FiddlerClassicCLI`를 삭제합니다.
3. 사용자가 저장한 `.saz`, `.farx`, 내보내기 또는 진단 파일을 삭제합니다.

## 문의

개인정보 보호 또는 보안 관련 문의는 [GitHub 이슈](https://github.com/SpecterShell/FiddlerClassicCLI/issues)를 열거나, 민감한 제보의 경우 [GitHub 비공개 취약점 제보](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new)를 이용해 주세요.
