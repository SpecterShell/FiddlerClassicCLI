# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | **한국어** | [Deutsch](../de/README.md) | [Français](../fr/README.md) | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | [Italiano](../it/README.md) | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

Windows용 Fiddler Classic 5.x 및 6.x을 위한 CLI와 MCP 서버입니다. 스크립트나 AI 에이전트에서 캡처된 트래픽을 조회하고, 요청을 재전송하며, AutoResponder 규칙과 중단점을 제어할 수 있습니다.

Progress Telerik과 제휴 관계가 아닙니다. 실제 트래픽 캡처는 Fiddler Classic이 담당합니다.

![Fiddler Classic과 Fiddler Classic CLI가 캡처된 세션을 나열하고 검사하는 화면](../images/cli-sessions-preview.webp)

## 요구 사항

- Windows x64
- Fiddler Classic 5.x 또는 6.x

## 설치

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

이 스크립트는 최신 GitHub 릴리스에서 `fiddler-classic-cli.exe`를 다운로드해 SHA-256 다이제스트를 검증하고 `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`에 설치합니다. 이어서 사용자 `PATH`를 갱신하고 Fiddler 확장을 배포하며, `pnpx`, `pnpm`, `npx` 또는 `corepack`이 있으면 에이전트 스킬도 설치합니다(건너뛰려면 `-SkipSkills`). 실행 전에 [install.ps1](../../scripts/install.ps1)을 확인하세요.

설치 후 Fiddler Classic을 다시 시작하세요. 첫 실행 시 Fiddler가 미확인 확장 파일 2개(`FiddlerClassicCLI.Bridge.dll`, `FiddlerClassicCLI.Protocol.dll`)의 허용 여부를 물을 수 있습니다. 허용한 뒤 연결 상태를 확인하세요:

```powershell
# Fiddler 설치, 확장 파일 및 로컬 연결 확인
fiddler-classic-cli doctor

# Fiddler 캡처 상태와 현재 세션 수 표시
fiddler-classic-cli status
```

오프라인 설치, 사용자 지정 경로, `gh attestation verify` 검증은 [설치 가이드](./installation.md)를 참고하세요.

## 빠른 시작

트래픽 캡처 및 조회:

```powershell
# 시스템 프록시를 연결하지 않고 Fiddler Classic 실행
fiddler-classic-cli app open

# Fiddler Classic을 Windows 시스템 프록시에 연결
fiddler-classic-cli capture start

# 지정한 호스트와 일치하는 캡처 세션 목록 조회
fiddler-classic-cli sessions list --host example.test

# 세션 1의 메타데이터와 원본 순서 헤더 표시
fiddler-classic-cli sessions show 1

# 세션 1의 원시 응답 본문을 파일로 저장
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Fiddler Classic을 Windows 시스템 프록시에서 분리
fiddler-classic-cli capture stop
```

실패한 요청 필터링 및 실시간 감시:

```powershell
# 지정한 호스트의 중단되었거나 HTTP 400+인 세션을 최대 20개 조회
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# 본문을 읽지 않고 세션 수, 크기 및 타이밍 요약
fiddler-classic-cli sessions list --host api.example.test --summary

# 새로 완료되는 POST 세션 5개를 JSON Lines로 스트리밍
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

세션 재전송, 비교 및 내보내기:

```powershell
# 조건부 헤더를 제거하고 세션 42를 재전송한 뒤 완료 대기
fiddler-classic-cli sessions replay 42 --unconditional --wait

# 두 세션의 메타데이터, 헤더, 타이밍 및 본문 해시 비교
fiddler-classic-cli sessions diff 41 42

# 세션 42를 cURL 명령으로 내보내기
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# 일치하는 세션을 HAR 1.2 아카이브로 내보내기
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

AutoResponder로 엔드포인트 스텁 응답 설정:

```powershell
# 정확한 URL에 HTTP 200을 반환하는 규칙 추가
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Local stub"

# 미일치 요청은 네트워크로 통과시키면서 AutoResponder 활성화
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

중단점으로 실시간 요청 일시 중지 및 수정:

```powershell
# 최대 60초 동안 보류되는 일회성 요청 중단점 설정
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# 일치하는 요청이 일시 중지될 때까지 최대 30초 대기
fiddler-classic-cli breakpoints wait --timeout 30

# 일시 중지된 중단점 bp-1에 헤더 추가 및 본문 교체
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# 일시 중지된 중단점 bp-1 재개
fiddler-classic-cli breakpoints resume bp-1
```

더 많은 예제는 [CLI 레퍼런스](./cli.md)에 있습니다.

## 명령어

인수 없이 `fiddler-classic-cli`나 하위 명령을 실행하면 도움말이 출력됩니다. 기계 판독 출력에는 `--json`을, 한 번의 호출에서 언어를 재정의하려면 `--locale`을 사용하세요(`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`).

```text
doctor | status
app detect|open|close|restart
capture start|stop
sessions list|watch|show|body|clear|remove|save|load|replay|export|diff|websocket
request send
autoresponder status|configure|rules
breakpoints status|arms|arm|disarm|list|wait|show|update|resume|abort
bridge install|uninstall
daemon start|status|stop|configure
mcp stdio|http|service|clients|connections
config token|locale
```

주요 동작:

- `sessions list`는 기본 100개(최대 1,000개)의 세션을 반환하며, `--summary`는 헤더나 본문을 읽지 않고 개수, 크기, 타이밍을 집계합니다.
- `sessions show`는 본문을 읽지 않고 메타데이터와 원래 순서의 헤더를 출력합니다.
- `sessions body`와 `sessions websocket ... get`은 원시 바이트를 스트리밍하며, `--output -`는 stdout에 페이로드 바이트만 기록합니다.
- `sessions export`는 `curl`, `raw-http` 또는 `har` 형식으로 내보냅니다.
- `app open`은 `-noattach`로 Fiddler를 시작하며, `app close`와 `app restart`는 확인 후 정상 창 종료를 요청합니다.
- 파괴적 명령에는 확인이 필요합니다(비대화형 환경에서는 `--yes`).

전체 플래그, 필터, 종료 코드는 [CLI 레퍼런스](./cli.md)를 참고하세요.

## MCP

### Stdio

```json
{
  "mcpServers": {
    "fiddler-classic-cli": {
      "command": "C:\\path\\to\\fiddler-classic-cli.exe",
      "args": ["mcp", "stdio"]
    }
  }
}
```

### HTTP

포그라운드 루프백 서버 실행(`config token show`의 Bearer 토큰이 항상 필요):

```powershell
fiddler-classic-cli mcp http
```

또는 상주 데몬 리스너 사용(기본값은 비활성화 및 루프백 전용):

```powershell
# 관리형 MCP HTTP 리스너를 루프백 포트 8877로 구성
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# 관리형 MCP HTTP 리스너 시작
fiddler-classic-cli mcp service enable

# 명명된 클라이언트 자격 증명을 생성하고 Bearer 토큰을 한 번만 출력
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### 도구

- 조회: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- 작업: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- 중단점: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

페이로드 도구는 메타데이터와 분리해 64 KiB 청크 단위로 반환합니다.

## Fiddler 패널

확장은 Fiddler Classic 내부에 `Fiddler Classic CLI` 탭(`Tools -> Fiddler Classic CLI`)을 추가해 상주 MCP HTTP 리스너, 승인된 클라이언트, 활성 연결, 명명된 파이프, 언어 및 데몬 종료 정책을 관리합니다.

![Fiddler Classic CLI 패널의 MCP 탭](../images/gui-mcp-tab.webp)

![Fiddler Classic CLI 패널의 설정 탭](../images/gui-settings-tab.webp)

`MCP`, `명명된 파이프`, `설정` 탭의 전체 컨트롤은 [Fiddler 패널 가이드](./gui.md)를 참고하세요.

## 스킬

에이전트 스킬은 [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md)에 있습니다. `PATH`에 `pnpx`, `pnpm`, `npx` 또는 `corepack`이 있으면 `install.ps1`이 자동으로 설치하며(`-SkipSkills`로 건너뛸 수 있음), 직접 설치할 수도 있습니다:

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## 보안

캡처된 트래픽은 가려지거나 수정되지 않으므로 출력에 비밀번호, 쿠키, 토큰이 포함될 수 있습니다. stdout, 내보내기 파일 및 SAZ 파일을 민감 데이터로 취급하세요.

- 로컬 IPC와 저장된 토큰은 현재 Windows 사용자로 제한됩니다.
- 원격 MCP HTTP 바인딩과 익명 `none` 인증은 명시적 확인이 필요합니다.
- `capture start|stop`은 Windows 시스템 프록시만 전환하며 인증서를 설치하거나 신뢰하지 않습니다.

보안 정책은 [SECURITY.md](./SECURITY.md), 개인정보 보호 내용은 [PRIVACY.md](./PRIVACY.md), 기여 안내 사항은 [CONTRIBUTING.md](./CONTRIBUTING.md)를 참고하세요.

## 문서

- [설치 가이드](./installation.md)
- [Fiddler 패널](./gui.md)
- [CLI 레퍼런스](./cli.md)
- [기능 유형](./feature-types.md)

## 빌드

.NET 10 SDK와 로컬 Fiddler Classic 설치가 필요합니다(기본 경로 외에 설치된 경우 `-p:FiddlerInstallDir="C:\path\to\Fiddler"` 지정):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

로컬 빌드를 설치하려면 `./scripts/install-local.ps1`을 실행하세요.

## 라이선스

Copyright 2026 SpecterShell. [Apache License 2.0](../../LICENSE).
