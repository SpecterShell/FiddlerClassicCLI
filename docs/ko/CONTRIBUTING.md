# Fiddler Classic CLI 기여 안내

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | [日本語](../ja/CONTRIBUTING.md) | **한국어** | [Deutsch](../de/CONTRIBUTING.md) | [Français](../fr/CONTRIBUTING.md) | [Español](../es/CONTRIBUTING.md) | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | [Русский](../ru/CONTRIBUTING.md) | [Italiano](../it/CONTRIBUTING.md) | [Polski](../pl/CONTRIBUTING.md) | [Türkçe](../tr/CONTRIBUTING.md) | [Čeština](../cs/CONTRIBUTING.md)

기여에 관심을 가져 주셔서 감사합니다. 풀 리퀘스트를 열기 전에 [AGENTS.md](../../AGENTS.md)의 저장소 엔지니어링 규칙과 [docs/README.md](../README.md)의 문서 색인을 먼저 확인해 주세요.

## 프로젝트 범위

- **Windows x64** 및 **Fiddler Classic 5.x / 6.x**만 대상으로 합니다.
- Fiddler Classic을 캡처 엔진으로 유지하며, 명시적인 `app open` / `app restart` (`-noattach`) 외에는 Fiddler를 자동 실행하지 않고 Windows 서비스나 MSI 설치, 인증서 생성/신뢰도 수행하지 않습니다.
- `Fiddler.exe`나 기타 Telerik 바이너리는 절대 재배포하지 않습니다.

## 빌드 및 테스트

`global.json`에 고정된 .NET SDK와 로컬 Fiddler Classic 컴파일 참조(기본값 `%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe`, 다른 경로인 경우 `-p:FiddlerInstallDir="C:\path\to\Fiddler"` 전달)를 사용합니다:

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

실환경 Fiddler 통합 테스트는 선택 실행이며 완료 후 Fiddler 상태를 복원합니다. `FIDDLER_CLASSIC_*_INTEGRATION` 환경 변수는 [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene)를 참고하세요.

## 문서, 지역화 및 보안

- 공개 동작이나 사용자 대상 문자열이 변경되면 지원되는 14개 로캘(`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) 전체의 문서(`README.md`, `docs/<locale>/`)와 지역화 카탈로그(`locales/<locale>/`)를 함께 일치시키세요.
- 비밀 키, 로컬 토큰, 캡처된 트래픽, `.saz`/`.farx`/`.har` 내보내기 파일, `artifacts/` 출력물은 절대 커밋하지 마세요.
- 보안 문제는 [SECURITY.md](./SECURITY.md)의 안내에 따라 비공개로 제보해 주세요.
