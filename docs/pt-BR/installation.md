# Instalação

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | **Português (Brasil)** | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

## Requisitos

- Windows x64
- Fiddler Classic 5.x ou 6.x
- Windows PowerShell 5.1 ou PowerShell 7+ (para o script de instalação)

## Instalar

Baixe e execute [install.ps1](../../scripts/install.ps1):

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Para inspecionar o script antes de executá-lo:

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

O instalador:

1. Baixa `fiddler-classic-cli.exe` do último lançamento no GitHub e verifica seu resumo SHA-256.
2. Copia o arquivo para `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`.
3. Adiciona esse diretório ao `PATH` do usuário.
4. Copia os dois assemblies da extensão do Fiddler (`FiddlerClassicCLI.Bridge.dll` e `FiddlerClassicCLI.Protocol.dll`) para `%USERPROFILE%\Documents\Fiddler2\Scripts`.
5. Instala a skill de agente `fiddler-classic-cli` usando o primeiro executor disponível no `PATH` (`pnpx`, `pnpm`, `npx` ou `corepack`). Se nenhum estiver instalado, pula essa etapa com um aviso. Em terminal interativo executa a CLI `skills` interativamente; com `-Json` ou E/S redirecionada passa `--global --yes`.

Ele não inicia o Fiddler Classic, não instala serviços do Windows e não altera certificados.

Reinicie o Fiddler Classic após a instalação. Na primeira abertura, o Fiddler pode pedir permissão para dois arquivos de extensão não verificados (`FiddlerClassicCLI.Bridge.dll` e `FiddlerClassicCLI.Protocol.dll`). Confirme e verifique a instalação:

```powershell
# Verificar ambiente local e instalação da ponte
fiddler-classic-cli doctor

# Exibir estado de captura e contagem de sessões
fiddler-classic-cli status
```

## Opções

Passe parâmetros para `install.ps1` quando precisar de uma versão específica, diretório personalizado ou saída para automação:

| Parâmetro | Padrão | Descrição |
| --- | --- | --- |
| `-Version` | `latest` | Tag de lançamento para baixar (por exemplo `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | Diretório de destino da instalação. |
| `-PackagePath` | nenhum | Arquivo `fiddler-classic-cli.exe` local, diretório de publicação ou ZIP de lançamento com `SHA256SUMS` adjacente. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | Repositório GitHub `owner/name` de origem. |
| `-NoPathUpdate` | desativado | Ignora a atualização do `PATH` do usuário e da sessão. |
| `-SkipBridge` | desativado | Instala apenas a CLI sem implantar a extensão do Fiddler. |
| `-SkipSkills` | desativado | Ignora a instalação da skill de agente via `pnpx`, `pnpm`, `npx` ou `corepack`. |
| `-Json` | desativado | Grava um único recibo JSON em stdout. |
| `-Locale` | `system` | Idioma de saída da instalação (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` ou `cs`). |

## Verificação

Verifique o executável baixado contra atestados de procedência de compilação do GitHub usando o GitHub CLI:

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

Cada lançamento também inclui um arquivo `SHA256SUMS` para verificação offline de checksums.

## Instalação offline

Coloque o ZIP de lançamento e seu arquivo `SHA256SUMS` correspondente no mesmo diretório e passe o ZIP para `-PackagePath`:

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

Você também pode apontar `-PackagePath` diretamente para um `fiddler-classic-cli.exe` confiável ou diretório de compilação local.

## Atualização

Execute `install.ps1` novamente para substituir o executável e atualizar a extensão do Fiddler. Se o Fiddler Classic estiver em execução, pare o daemon (`fiddler-classic-cli daemon stop`) e reinicie o Fiddler após a atualização para carregar os novos arquivos da extensão.

## Desinstalação

1. Pare o daemon em segundo plano se estiver em execução:

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Remova a extensão do Fiddler:

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. Reinicie o Fiddler Classic para que a extensão não seja mais carregada.
4. Exclua `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` e remova-o do `PATH` do usuário.
5. Exclua `%LOCALAPPDATA%\FiddlerClassicCLI` se também quiser remover configurações salvas, tokens e preferência de idioma.

## Painel no Fiddler

Quando carregada, a extensão adiciona uma aba `Fiddler Classic CLI` dentro do Fiddler Classic com três subabas:

- `MCP`: configurar e alternar o listener persistente MCP HTTP, gerenciar clientes autorizados e inspecionar ou desconectar conexões ativas.
- `Pipes nomeados`: inspecionar o status dos pipes da ponte e do daemon.
- `Opções`: trocar o idioma (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), configurar a inicialização e a autenticação do MCP e a política de encerramento do daemon, consultar versões instaladas e abrir a documentação.

Consulte o [guia do painel no Fiddler](gui.md) para ver capturas de tela e descrições detalhadas dos controles.

## Compilação

Compilar a partir do código-fonte requer o SDK .NET 10 e uma instalação local do Fiddler Classic. Se o Fiddler estiver fora do caminho padrão, passe `-p:FiddlerInstallDir="C:\path\to\Fiddler"`.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Instale a publicação local para o usuário atual:

```powershell
./scripts/install-local.ps1
```
