# 설치 가이드

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | **한국어** | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

## 요구 사항

- Windows x64
- Fiddler Classic 5.x 또는 6.x
- Windows PowerShell 5.1 또는 PowerShell 7+(설치 스크립트 실행용)

## 설치

[install.ps1](../../scripts/install.ps1)을 다운로드해 실행합니다:

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

실행 전에 스크립트 내용을 확인하려면:

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

설치 관리자가 수행하는 작업:

1. 최신 GitHub 릴리스에서 `fiddler-classic-cli.exe`를 다운로드하고 SHA-256 다이제스트를 검증합니다.
2. `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`에 배치합니다.
3. 해당 디렉터리를 사용자 `PATH`에 추가합니다.
4. 두 Fiddler 확장 어셈블리(`FiddlerClassicCLI.Bridge.dll`, `FiddlerClassicCLI.Protocol.dll`)를 `%USERPROFILE%\Documents\Fiddler2\Scripts`에 복사합니다.
5. `PATH`에서 가장 먼저 찾은 실행기(`pnpx`, `pnpm`, `npx`, `corepack`)로 `fiddler-classic-cli` 에이전트 스킬을 설치합니다. 실행기가 없으면 안내 후 건너뜁니다. 대화형 터미널에서는 `skills` CLI를 대화형으로 실행하며, `-Json`이나 리디렉션된 I/O에서는 `--global --yes`를 전달합니다.

설치 관리자는 Fiddler Classic을 자동 실행하거나 Windows 서비스를 설치하거나 인증서를 건드리지 않습니다.

설치 후 Fiddler Classic을 다시 시작하세요. 첫 실행 시 Fiddler가 미확인 확장 파일 2개(`FiddlerClassicCLI.Bridge.dll`, `FiddlerClassicCLI.Protocol.dll`)의 허용 여부를 물을 수 있습니다. 확인한 뒤 설치 상태를 점검하세요:

```powershell
# Fiddler 설치, 확장 파일 및 로컬 연결 확인
fiddler-classic-cli doctor

# Fiddler 캡처 상태와 현재 세션 수 표시
fiddler-classic-cli status
```

## 옵션

특정 버전, 설치 경로 또는 스크립트용 출력이 필요하면 `install.ps1`에 매개변수를 전달하세요:

| 매개변수 | 기본값 | 설명 |
| --- | --- | --- |
| `-Version` | `latest` | 다운로드할 릴리스 태그(예: `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | 대상 설치 디렉터리. |
| `-PackagePath` | 없음 | 로컬 `fiddler-classic-cli.exe`, 게시 디렉터리 또는 같은 폴더에 `SHA256SUMS`가 있는 릴리스 ZIP. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | 다운로드 대상 GitHub `owner/name`. |
| `-NoPathUpdate` | 끔 | 사용자 및 세션 `PATH` 갱신을 건너뜁니다. |
| `-SkipBridge` | 끔 | Fiddler 확장을 배포하지 않고 CLI만 설치합니다. |
| `-SkipSkills` | 끔 | `pnpx`, `pnpm`, `npx`, `corepack`을 통한 에이전트 스킬 설치를 건너뜁니다. |
| `-Json` | 끔 | stdout에 단일 JSON 결과를 출력합니다. |
| `-Locale` | `system` | 설치 실행 출력 언어(`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`). |

## 검증

GitHub CLI로 다운로드한 실행 파일의 GitHub 빌드 출처 증명(attestation)을 검증합니다:

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

각 릴리스에는 오프라인 체크섬 검증용 `SHA256SUMS` 파일도 포함됩니다.

## 오프라인 설치

릴리스 ZIP과 일치하는 `SHA256SUMS` 파일을 같은 디렉터리에 두고 `-PackagePath`로 ZIP을 지정하세요:

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

신뢰할 수 있는 `fiddler-classic-cli.exe`나 로컬 빌드 디렉터리를 `-PackagePath`에 직접 지정할 수도 있습니다.

## 업데이트

`install.ps1`을 다시 실행해 실행 파일을 교체하고 Fiddler 확장을 갱신합니다. Fiddler Classic이 실행 중이라면 데몬을 중지(`fiddler-classic-cli daemon stop`)하고 업데이트 후 Fiddler를 다시 시작해 새 확장 파일을 로드하세요.

## 제거

1. 백그라운드 데몬이 실행 중이면 중지합니다:

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Fiddler 확장을 제거합니다:

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. 확장이 더 이상 로드되지 않도록 Fiddler Classic을 다시 시작합니다.
4. `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`를 삭제하고 사용자 `PATH`에서 제거합니다.
5. 저장된 구성, 토큰, 언어 기본 설정까지 삭제하려면 `%LOCALAPPDATA%\FiddlerClassicCLI`도 삭제합니다.

## Fiddler 패널

확장이 로드되면 Fiddler Classic 내부에 3개의 하위 탭이 있는 `Fiddler Classic CLI` 탭이 추가됩니다:

- `MCP`: 상주 MCP HTTP 리스너 구성 및 전환, 승인된 클라이언트 관리, 활성 연결 조회 및 해제.
- `명명된 파이프`: 브리지 및 데몬 파이프 상태 확인.
- `설정`: 언어 전환(`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), MCP 시작/인증 및 데몬 종료 정책 구성, 설치 버전 확인 및 문서 열기.

스크린샷과 상세 컨트롤 설명은 [Fiddler 패널 가이드](gui.md)를 참고하세요.

## 빌드

소스에서 빌드하려면 .NET 10 SDK와 로컬 Fiddler Classic 설치가 필요합니다. 기본 경로 외에 설치되어 있으면 `-p:FiddlerInstallDir="C:\path\to\Fiddler"`를 전달하세요.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

현재 사용자용으로 로컬 게시 출력을 설치합니다:

```powershell
./scripts/install-local.ps1
```

---

참고: [README](./README.md) | [Fiddler 패널](./gui.md) | [CLI 레퍼런스](./cli.md) | [기능 유형](./feature-types.md)
