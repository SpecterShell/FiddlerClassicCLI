# 보안 정책

[English](../../SECURITY.md) | [简体中文](../zh-Hans/SECURITY.md) | [繁體中文](../zh-Hant/SECURITY.md) | [日本語](../ja/SECURITY.md) | **한국어** | [Deutsch](../de/SECURITY.md) | [Français](../fr/SECURITY.md) | [Español](../es/SECURITY.md) | [Português (Brasil)](../pt-BR/SECURITY.md) | [Русский](../ru/SECURITY.md) | [Italiano](../it/SECURITY.md) | [Polski](../pl/SECURITY.md) | [Türkçe](../tr/SECURITY.md) | [Čeština](../cs/SECURITY.md)

## 제보 방법

보안 문제는 [GitHub 비공개 취약점 제보](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new)를 통해 비공개로 제보해 주세요.

취약점이 의심될 때 공개 이슈를 열지 마세요. 실제 캡처된 트래픽, 토큰, 쿠키 또는 SAZ/FARX 파일은 절대 첨부하지 말고 합성 데이터를 사용한 최소 재현 단계를 포함해 주세요.

## 적용 범위

보안 수정은 Windows x64 및 Fiddler Classic 5.x/6.x 환경의 최신 Fiddler Classic CLI 릴리스를 대상으로 합니다.

Fiddler Classic, 확장, CLI 및 백그라운드 데몬은 현재 Windows 사용자 권한으로 실행됩니다. 로컬 IPC 채널, 저장된 구성 및 보관된 토큰은 해당 사용자로 제한되며, 명명된 클라이언트 토큰은 SHA-256 해시로만 저장됩니다. 동일한 Windows 사용자로 실행되는 다른 프로세스는 동일한 파일과 로컬 엔드포인트에 접근할 수 있으며, 이 프로젝트는 동일 사용자 악성코드를 격리하지 않습니다.

## 캡처 데이터

Fiddler 세션에는 비밀번호, 쿠키, API 키 및 개인 데이터가 포함되는 경우가 많습니다. Fiddler Classic CLI는 캡처된 헤더, 본문 및 WebSocket 프레임을 가리거나 수정하지 않고 그대로 반환합니다.

- 터미널 출력, MCP 대화 기록, 내보내기(`curl`, `raw-http`, `har`) 및 SAZ/FARX 파일을 민감 데이터로 취급하세요.
- `sessions list --summary`는 헤더와 본문을 생략하지만 호스트 이름과 개수는 포함합니다.
- `doctor --output`은 트래픽, 토큰, 클라이언트 이름, LAN IP, 로컬 경로 없이 메타데이터 전용 보고서(버전, 기능, 리스너 상태, 고정 오류 메시지)만 기록합니다. 공유하기 전에 내용을 검토하세요.

## MCP HTTP

두 가지 HTTP 리스너가 있습니다:

- `mcp http`(포그라운드): 항상 루프백 전용이며 항상 Bearer 토큰이 필요합니다.
- `mcp service`(데몬 관리): 기본값은 비활성화 및 루프백 전용이며 `--authentication non-loopback`을 사용합니다.

`mcp service` 인증 모드:

| 모드 | 동작 |
| --- | --- |
| `required` | 모든 요청에 유효한 Bearer 토큰이 필요합니다. |
| `non-loopback` | 기본값. 로컬과 원격 소켓 IP가 모두 루프백일 때만 Bearer 검사를 건너뜁니다. |
| `none` | 연결 가능한 모든 클라이언트에 대해 Bearer 검사를 건너뜁니다. 확인이 필요합니다. |

주요 규칙:

- `Host`, `Forwarded`, `X-Forwarded-For` 헤더는 `non-loopback` 예외를 부여하지 않습니다. 같은 머신에서 보낸 요청이라도 LAN IP로 연결하면 토큰이 필요합니다.
- `non-loopback` 또는 `none` 모드에서는 같은 머신의 다른 Windows 계정과 루프백으로 연결하는 로컬 리버스 프록시가 전체 MCP 권한으로 리스너에 접근할 수 있습니다. 공용 머신이나 로컬 릴레이 뒤에서는 `required`를 사용하세요.
- 원격 바인딩(`all` 또는 비루프백 `selected` 주소)은 평문 HTTP를 사용하며 명시적 확인이 필요합니다. 네트워크 경로상의 누구나 트래픽을 읽고 Bearer 토큰을 재사용할 수 있습니다.
- 두 HTTP 리스너 모두 유효한 자격 증명이 있더라도 브라우저 `Origin` 헤더가 포함된 모든 요청을 거부합니다(HTTP 403). 익명 요청은 DNS 리바인딩을 차단하기 위해 수신 소켓 주소 및 포트(또는 루프백의 `localhost`)와 일치하는 `Host` 헤더도 필요합니다.
- 바인딩 모드, 포트 또는 인증 모드를 변경하기 전에 `mcp service`를 중지하세요. 클라이언트 토큰을 해제하면 새 요청이 즉시 거부되고 해당 클라이언트의 활성 관리형 HTTP 연결이 끊어집니다.
- 클라이언트 메타데이터(`clientInfo` 및 기능 정보)는 신뢰하지 않으며 권한을 부여하지 않습니다.

## 로컬 접근

- `capture start`와 `capture stop`은 Fiddler Classic을 Windows 시스템 프록시에 연결하거나 분리할 뿐입니다. 캡처를 중지해도 Fiddler 프록시 포트로 직접 라우팅된 클라이언트는 차단되지 않습니다.
- 이 프로젝트는 TLS 인증서를 생성, 설치 또는 신뢰하지 않으며 Windows 방화벽 규칙이나 네트워크 경로도 수정하지 않습니다. HTTPS 복호화는 Fiddler Classic에서만 구성합니다.
- `scripts/install.ps1`은 `fiddler-classic-cli.exe`를 실행하기 전에 GitHub SHA-256 에셋 다이제스트를 검증합니다(로컬 ZIP 설치에서는 일치하는 `SHA256SUMS` 항목 필요). `-SkipSkills`가 설정되지 않으면 `PATH`에서 가장 먼저 찾은 `pnpx`, `pnpm`, `npx` 또는 `corepack`을 호출해 에이전트 스킬을 설치합니다. 신뢰하는 출처의 릴리스와 스크립트만 실행하세요.

## 트래픽 변경

- AutoResponder 규칙은 Fiddler Classic에 그대로 전달됩니다. 기본 동작으로 요청을 리디렉션, 지연, 차단, 합성 응답하거나 현재 Windows 사용자가 접근할 수 있는 파일을 읽을 수 있습니다. 에이전트가 제안한 규칙은 활성화하기 전에 검토하세요.
- 중단점은 전달 전 실시간 요청이나 응답을 일시 중지하고 편집합니다. 관리형 중단점 규칙은 기본값이 일회성이며 제한된 보류 시간 후 일시 중지된 트래픽을 해제합니다. Fiddler에서 직접 설정한 수동 일시 중지에는 브리지 제한 시간이 없습니다.
- 파괴적 작업(`app close|restart`, 세션 또는 규칙 전체 삭제, 규칙 제거, SAZ/FARX/내보내기 덮어쓰기, 중단점 중단, 토큰 해제, 클라이언트 연결 해제, 원격 또는 비인증 HTTP 활성화)에는 명시적 확인이 필요합니다(CLI의 `--yes` 또는 MCP 확인 인수).
- `app close`와 `app restart`는 현재 사용자 프로세스 소유권을 확인하고 정상 창 종료를 요청하며, Fiddler를 강제 종료하거나 기본 대화 상자를 임의로 닫지 않습니다.
- `daemon stop`과 유휴 데몬 종료는 토큰을 해제하거나 저장된 HTTP 시작 정책을 비활성화하지 않습니다. 접근을 종료하려면 관리형 서비스를 비활성화하거나 자격 증명을 해제하세요.
