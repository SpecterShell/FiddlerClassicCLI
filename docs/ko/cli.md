# CLI 레퍼런스

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | **한국어** | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

## 기본 사항

인수 없이 `fiddler-classic-cli`나 하위 명령을 실행하면 도움말이 표시됩니다. 설치된 버전을 확인하려면 `--version`을 전달하세요.

모든 명령에서 사용할 수 있는 전역 옵션:

- `--json`: 구조화된 JSON을 stdout에 출력합니다(오류 JSON은 영어 유지).
- `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs`: 한 번의 명령 실행에 대해 표시 언어를 재정의합니다.

출력 스트림:

- stdout에는 선언된 출력만 기록됩니다(사람용 표, `--json`, `--output -` 원시 바이트 또는 `mcp stdio`).
- stderr에는 오류와 진단 정보가 기록됩니다.
- `@`로 시작하는 인수 값은 그대로 유지됩니다(응답 파일 기능 비활성화).
- 파괴적 명령에는 확인이 필요하며, 스크립트에서는 `--yes`(`-y`)를 전달합니다.
- 리디렉션된 stdout과 `NO_COLOR`는 일반 ASCII 표를 렌더링하며, 좁은 터미널은 세로 스택 형식으로 전환됩니다.

## 언어

CLI와 Fiddler 패널 모두에 적용되며 `%LOCALAPPDATA%\FiddlerClassicCLI\config.json`의 `Locale` 필드에 저장되는 표시 언어(`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`)를 구성합니다.

```powershell
# 저장된 언어 설정과 실제 표시 언어 확인
fiddler-classic-cli config locale show

# 한국어를 기본 언어로 저장
fiddler-classic-cli config locale set ko

# 단일 명령에 대해서만 표시 언어 재정의
fiddler-classic-cli status --locale en
```

## 진단

로컬 Fiddler Classic 설치, 연결 상태 및 캡처 상태를 점검합니다.

```powershell
# 모든 로컬 환경 및 연결 검사 실행
fiddler-classic-cli doctor

# 트래픽이나 토큰 없이 메타데이터 전용 진단 보고서 저장
fiddler-classic-cli doctor --output report.json

# 실시간 캡처 상태, 프록시 포트 및 세션 수 표시
fiddler-classic-cli status
```

## Fiddler 앱

프로세스를 강제 종료하거나 기본 대화 상자를 임의로 닫지 않고 현재 사용자의 Fiddler Classic 프로세스를 관리합니다.

```powershell
# 설치된 Fiddler Classic 실행 파일과 실행 중인 프로세스 나열
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# -noattach 옵션으로 Fiddler Classic 시작
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# 실행 중인 Fiddler Classic 프로세스에 정상 창 종료 요청
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Fiddler Classic을 닫고 -noattach 옵션으로 재실행
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## 캡처

인증서를 설치하거나 신뢰하지 않고 Fiddler Classic의 Windows 시스템 프록시 캡처를 전환합니다.

```powershell
# Fiddler Classic을 Windows 시스템 프록시에 연결
fiddler-classic-cli capture start

# Fiddler Classic을 Windows 시스템 프록시에서 분리
fiddler-classic-cli capture stop
```

## 세션

캡처된 HTTP(S) 세션과 WebSocket 프레임을 조회, 감시, 재전송, 보관 및 관리합니다. 페이로드는 디코딩되거나 가려지지 않으며 `.saz` 경로는 절대 경로여야 합니다.

```powershell
# 캡처된 세션을 나열하거나 개수, 크기 및 타이밍 집계(--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# 제한 시간 또는 개수에 도달할 때까지 새로 완료된 세션 감시
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# 본문을 읽지 않고 세션 메타데이터와 원본 순서 헤더 표시
fiddler-classic-cli sessions show <session-id>

# 원시 요청 또는 응답 본문을 파일 또는 stdout(-)에 기록
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# 두 세션의 메타데이터, 헤더, 타이밍 및 본문 해시 비교
fiddler-classic-cli sessions diff <left-id> <right-id>

# Fiddler Classic에서 모든 세션 지우기
fiddler-classic-cli sessions clear --yes

# Fiddler Classic에서 지정한 세션 ID 제거
fiddler-classic-cli sessions remove --ids 1 2 --yes

# 전체 또는 선택한 세션을 SAZ 아카이브로 저장
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# SAZ 아카이브에서 Fiddler Classic으로 세션 불러오기
fiddler-classic-cli sessions load <absolute-path.saz>

# Fiddler Classic을 통해 캡처된 세션 재전송
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# 터널 세션에서 캡처된 WebSocket 프레임 나열
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# 원시 WebSocket 프레임 페이로드를 파일 또는 stdout(-)에 기록
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

예제:

```powershell
# 느리고 실패한 API 응답 찾기
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# 세션 42의 메타데이터와 헤더 검사
fiddler-classic-cli sessions show 42

# 세션 42의 원시 응답 본문을 디스크에 저장
fiddler-classic-cli sessions body 42 --direction response --output response.json

# 세션 42의 원시 응답 바이트를 stdout으로 스트리밍
fiddler-classic-cli sessions body 42 --direction response --output -

# 다음 3개의 완료된 POST 요청을 JSON Lines로 감시
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# 조건부 헤더 없이 세션 42 재전송 후 완료 대기
fiddler-classic-cli sessions replay 42 --unconditional --wait

# 원본 세션과 재전송된 세션 비교
fiddler-classic-cli sessions diff 42 43

# 선택한 세션을 SAZ 아카이브로 저장
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# 세션 50의 처음 20개 WebSocket 프레임 나열
fiddler-classic-cli sessions websocket 50 list --limit 20

# 세션 50의 프레임 0 페이로드 내보내기
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## 필터

`sessions list`, `sessions watch` 및 HAR `sessions export`에서 공통으로 사용하는 필터 옵션입니다:

| 옵션 | 의미 |
| --- | --- |
| `--min-id`, `--max-id` | 포함 세션 ID 범위(`list` 및 HAR `export`). |
| `--method` | 정확한 HTTP 메서드. |
| `--host` | 호스트 부분 문자열. |
| `--url` | 전체 URL 부분 문자열. |
| `--status` | 정확한 HTTP 상태 코드. |
| `--content-type` | 응답 `Content-Type` 부분 문자열. |
| `--process` | 클라이언트 프로세스 부분 문자열. |
| `--header-name`, `--header-value` | 정확한 헤더 이름 / 헤더 값 부분 문자열(요청 또는 응답). |
| `--min-duration-ms`, `--max-duration-ms` | 소요 시간 범위(밀리초). |
| `--protocol` | 정확한 프로토콜 문자열(예: `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | 요청 및 응답 합산 본문 바이트 범위. |
| `--errors-only`, `--successful-only` | 중단되었거나 HTTP 400+인 세션만 포함하거나 제외(상호 배타적). |
| `--body-contains` | 제한된 본문 접두사 내 정확한 UTF-8 부분 문자열. |
| `--body-direction` | 본문 검색 대상: `request` 또는 `response`(기본값 `response`). |
| `--body-search-bytes` | 세션당 검색할 최대 접두사 바이트 수(기본값 65,536, 최대 1,048,576). |

## 내보내기

헤더나 본문을 가리지 않고 캡처된 트래픽을 `curl`, `raw-http` 또는 HAR 1.2로 내보냅니다.

```powershell
# 단일 세션을 cURL 명령 또는 원시 HTTP 요청으로 내보내기
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# 필터링된 세션을 HAR 1.2 파일로 내보내기
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

예제:

```powershell
# 세션 42의 cURL 명령을 stdout에 출력
fiddler-classic-cli sessions export 42 --format curl --output -

# 세션 42의 캡처된 원본 와이어 요청 저장
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# 일치하는 세션 최대 50개를 HAR 1.2 파일로 내보내기
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# 포함 ID 범위를 사용해 단일 세션을 HAR 1.2로 내보내기
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## 요청 전송

Fiddler Classic을 통해 `http://` 또는 `https://` 요청을 전송합니다(`--body`와 `--body-file`은 상호 배타적, 최대 4 MiB).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

예제:

```powershell
# GET 요청을 보내고 캡처된 세션 대기
fiddler-classic-cli request send https://api.example.test/health --wait

# 인라인 본문으로 JSON POST 요청 전송
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# PUT으로 바이너리 파일 업로드
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Fiddler Classic AutoResponder 스위치와 순서가 있는 규칙을 관리합니다(최대 5,000개 규칙, Fiddler가 직접 평가).

```powershell
# AutoResponder 스위치와 규칙 수 표시
fiddler-classic-cli autoresponder status

# AutoResponder 전역 스위치 업데이트
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# 평가 순서대로 규칙 나열
fiddler-classic-cli autoresponder rules list

# 일치/동작 규칙 추가
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# 기존 규칙의 필드 업데이트
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# 규칙을 0부터 시작하는 인덱스로 이동
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# 단일 규칙 제거
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# 모든 AutoResponder 규칙 지우기
fiddler-classic-cli autoresponder rules clear --yes

# 모든 규칙을 FARX 파일로 저장
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# FARX 파일에서 규칙을 불러오거나 교체
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

예제:

```powershell
# 150ms 지연이 있는 로컬 파일 응답 규칙 추가
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150

# 폴스루와 규칙별 지연을 켜고 AutoResponder 활성화
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# 활성 규칙과 ID 조회
fiddler-classic-cli autoresponder rules list

# 모든 AutoResponder 규칙을 FARX 파일로 백업
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## 중단점

Fiddler Classic에서 실시간 트래픽을 일시 중지, 편집, 재개 또는 중단합니다(기본값 일회성, 기본 보류 30초 / 최대 300초, 최대 규칙 128개 및 대기 중 일시 중지 128개).

```powershell
# 활성 규칙과 현재 일시 중지된 세션 표시
fiddler-classic-cli breakpoints status

# 활성 중단점 규칙 나열
fiddler-classic-cli breakpoints arms

# 요청 또는 응답 중단점 설정
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# 이미 일시 중지된 세션을 재개하지 않고 활성 규칙 제거
fiddler-classic-cli breakpoints disarm <arm-id>

# 현재 일시 중지된 중단점 나열
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# 시퀀스 커서 이후 새로 일시 중지된 중단점 대기
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# 일시 중지된 중단점의 메타데이터와 헤더 표시
fiddler-classic-cli breakpoints show <breakpoint-id>

# 재개하기 전에 일시 중지된 요청 또는 응답 수정
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# 일시 중지된 세션 재개
fiddler-classic-cli breakpoints resume <breakpoint-id>

# 일시 중지된 세션 중단
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

예제:

```powershell
# POST 호출에 대한 일회성 요청 중단점 설정
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# 일치하는 요청이 일시 중지될 때까지 최대 30초 대기
fiddler-classic-cli breakpoints wait --timeout 30

# 일시 중지된 요청 검사
fiddler-classic-cli breakpoints show bp-1

# 헤더를 주입하고 If-None-Match 제거
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# 수정된 요청 재개
fiddler-classic-cli breakpoints resume bp-1

# HTTP 500에 대한 응답 중단점 설정
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# 500 응답이 일시 중지될 때까지 대기
fiddler-classic-cli breakpoints wait --timeout 30

# 상태와 응답 본문 교체
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# 수정된 응답 재개
fiddler-classic-cli breakpoints resume bp-2
```

## 데몬

요청을 릴레이하고 관리형 HTTP를 호스팅하는 백그라운드 데몬을 제어합니다(자동 종료 기본값은 `never`, `idle`은 `1`~`10080`분 지정).

```powershell
# 백그라운드 데몬이 실행 중이 아니면 시작
fiddler-classic-cli daemon start

# 데몬 프로세스, 파이프 및 종료 정책 상태 표시
fiddler-classic-cli daemon status

# 백그라운드 데몬과 MCP HTTP 리스너 중지
fiddler-classic-cli daemon stop

# 자동 유휴 종료 정책 구성
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

stdio 또는 루프백 HTTP로 포그라운드 MCP 서버를 실행합니다(본문 및 WebSocket 도구는 호출당 최대 64 KiB 반환).

포그라운드 stdio 서버:

```powershell
fiddler-classic-cli mcp stdio
```

포그라운드 루프백 HTTP 서버 및 토큰 관리:

```powershell
# 포그라운드 루프백 HTTP MCP 서버 시작
fiddler-classic-cli mcp http [--port 8877]

# 기본 HTTP Bearer 토큰 출력
fiddler-classic-cli config token show

# 새 기본 HTTP Bearer 토큰 생성 및 저장
fiddler-classic-cli config token rotate
```

MCP 도구 그룹(총 36개 도구):

- 조회: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- 작업: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- 중단점: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## 관리형 HTTP

데몬이 소유한 MCP HTTP 리스너, 클라이언트 및 연결을 관리합니다(기본값은 비활성화 및 루프백 전용, `--authentication non-loopback`, 브라우저 `Origin` 헤더 항상 거부).

```powershell
# 저장된 관리형 HTTP 리스너 설정과 실시간 상태 표시
fiddler-classic-cli mcp service status

# 바인딩 모드, 주소, 포트, 시작 정책 및 인증 구성
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# 관리형 HTTP 리스너 활성화 및 시작
fiddler-classic-cli mcp service enable [--yes]

# 관리형 HTTP 리스너 비활성화 및 중지
fiddler-classic-cli mcp service disable [--yes]

# 토큰을 출력하지 않고 승인된 명명 클라이언트 나열
fiddler-classic-cli mcp clients list

# 명명된 클라이언트를 승인하고 Bearer 토큰을 한 번만 출력
fiddler-classic-cli mcp clients authorize --name "Local agent"

# 명명된 클라이언트 권한 해제 및 활성 연결 끊기
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# 활성 관리형 HTTP 연결 나열
fiddler-classic-cli mcp connections list

# 활성 관리형 HTTP 연결 하나 끊기
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

예제:

```powershell
# 루프백에서도 Bearer 토큰을 요구하고 자동 시작하도록 구성
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# 관리형 HTTP 리스너 시작
fiddler-classic-cli mcp service enable

# 자동화용 명명 클라이언트 승인
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## 스크립트 예제

`--json`을 PowerShell 파이프라인과 결합해 세션 검사와 중단점을 자동화합니다.

가장 최근에 실패한 세션 검사:

```powershell
# 최신 오류 세션을 JSON으로 가져오기
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # 실패한 세션의 헤더와 메타데이터 출력
    fiddler-classic-cli sessions show $id
    # 분석을 위해 원시 응답 본문 저장
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

일시 중지된 요청을 동적으로 수정:

```powershell
# 일회성 요청 중단점 설정
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# 다음 일시 중지된 요청을 대기하고 중단점 ID 파싱
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # 일시 중지된 요청에 추적 헤더 추가
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # 수정된 요청 재개
    fiddler-classic-cli breakpoints resume $id
}
```

## 종료 코드

모든 명령이 반환하는 프로세스 종료 코드입니다:

| 코드 | 의미 |
| --- | --- |
| `0` | 성공 또는 도움말 출력. |
| `1` | 예기치 않은 내부 오류. |
| `2` | 잘못된 인수, 잘못된 요청 또는 프로토콜 불일치. |
| `3` | Fiddler Classic이 설치되지 않음. |
| `4` | Fiddler Classic, 브리지 또는 데몬을 사용할 수 없음. |
| `5` | 작업 거부, 항목을 찾을 수 없음, 충돌 또는 확인 누락. |
| `6` | 작업 시간 초과. |

---

참고: [README](./README.md) | [설치 가이드](./installation.md) | [기능 유형](./feature-types.md)
