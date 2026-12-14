# 기능 유형

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | **한국어** | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Fiddler Classic CLI의 모든 공개 기능은 동작이 Fiddler Classic 자체에서 나오는지, 호스트 측 코드에서 구현되는지에 따라 분류됩니다.

## 유형

| 유형 | 의미 |
| --- | --- |
| `Native` | Fiddler Classic을 직접 호출하며 일치, 규칙, 재전송, 보관 또는 프록시 동작을 Fiddler에 위임합니다. |
| `Native adapter` | 기본 엔진을 대체하지 않고 Fiddler Classic 기능에 안정적인 ID, 청크 읽기, 제한 시간 또는 구조화된 출력을 덧붙입니다. |
| `Custom` | Fiddler Classic이 캡처한 원시 데이터를 기반으로 읽기 전용 분석이나 내보내기 서식을 구현합니다. |
| `Hybrid` | Fiddler 기본 훅 또는 작업을 호스트 측 오케스트레이션, 필터링 또는 제한 시간 대기와 결합합니다. |
| `Host` | Fiddler Classic 외부에서 실행됩니다(CLI, 데몬, MCP 서버, 설치 관리자, 구성 또는 프로세스 제어). |

## 매트릭스

| 영역 | 유형 | 비고 |
| --- | --- | --- |
| 프록시 캡처(`capture start`, `capture stop`) | `Native` | Fiddler Classic 시스템 프록시 연결을 직접 전환합니다. |
| SAZ 아카이브(`sessions save`, `sessions load`) | `Native` | Fiddler Classic의 SAZ 읽기/쓰기 기능을 사용합니다. |
| 요청 재전송 및 전송(`sessions replay`, `request send`) | `Native` | Fiddler Classic을 통해 요청을 대기열에 넣으며, `--wait`는 제한 시간 대기를 추가합니다(`Hybrid`). |
| AutoResponder 규칙 및 `.farx` 파일 | `Native adapter` | 규칙 평가와 `.farx` 입출력을 Fiddler Classic에 위임하면서 안정적인 규칙 ID를 노출합니다. |
| 중단점(`breakpoints *`) | `Hybrid` | Fiddler Classic 요청/응답 훅에 보류 제한 시간, 규칙 필터 및 원격 수정을 결합합니다. |
| 세션 목록, 상세 정보, 원시 본문, WebSocket | `Native adapter` | Fiddler 세션 상태를 스냅샷해 제한된 페이지와 청크 단위 원시 바이트 읽기를 제공합니다. |
| 세션 감시(`sessions watch`, `wait_for_network_request`) | `Hybrid` | 필터 일치 및 제한 시간과 함께 Fiddler 세션 완료 이벤트를 대기합니다. |
| 세션 요약, 비교 및 내보내기(`curl`, `raw-http`, `har`) | `Custom` | 수정되지 않은 캡처 증거 데이터로 집계, 비교 및 내보내기 파일을 계산합니다. |
| Fiddler 앱 제어(`app detect`, `open`, `close`, `restart`) | `Host` | 현재 사용자 Fiddler 프로세스를 탐지, 실행(`-noattach`) 및 정상 종료합니다. |
| 브리지 설치, 데몬, MCP stdio/HTTP, 구성, `doctor` | `Host` | 로컬 확장 파일, 데몬 수명 주기, MCP 전송, 토큰, 언어 및 진단을 관리합니다. |
| Fiddler 패널(`MCP`, `명명된 파이프`, `설정`) | `Hybrid` | Fiddler Classic 내부에 호스팅되어 로컬 데몬과 상태 및 설정을 주고받습니다. |

## 실환경 테스트

기본 `dotnet test`는 Fiddler Classic을 실행하거나 수정하지 않고 수행됩니다. 실환경 Fiddler 통합 테스트는 환경 변수로 명시적으로 활성화하며 실행 후 원래 상태를 복원합니다:

| 환경 변수 | 범위 |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | 실행 중인 Fiddler Classic 인스턴스에 대한 읽기 전용 검사. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | 실시간 재전송, 요청 전송, AutoResponder 및 중단점 테스트. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | 실시간 세션 전체 삭제 및 개별 제거 테스트. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | 실시간 시스템 프록시 전환 테스트. |
| `FIDDLER_CLASSIC_PIPE_NAME` | 격리된 테스트를 위한 선택적 파이프 이름 재정의. |

---

참고: [README](./README.md) | [설치 가이드](./installation.md) | [CLI 레퍼런스](./cli.md)
