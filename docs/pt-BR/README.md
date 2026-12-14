# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | [Français](../fr/README.md) | [Español](../es/README.md) | **Português (Brasil)** | [Русский](../ru/README.md) | [Italiano](../it/README.md) | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

Interface de linha de comando e servidor MCP para Fiddler Classic 5.x e 6.x no Windows. Inspecione tráfego capturado, repita requisições, edite regras do AutoResponder e controle breakpoints a partir de scripts ou agentes de IA.

Sem afiliação à Progress Telerik. O Fiddler Classic continua sendo o motor de captura.

![Fiddler Classic com o Fiddler Classic CLI listando e inspecionando uma sessão capturada](../images/cli-sessions-preview.webp)

## Requisitos

- Windows x64
- Fiddler Classic 5.x ou 6.x

## Instalação

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Esse comando baixa `fiddler-classic-cli.exe` do último lançamento no GitHub, verifica o resumo SHA-256, instala em `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`, atualiza o `PATH` do usuário, instala a extensão do Fiddler e instala a skill de agente quando `pnpx`, `pnpm`, `npx` ou `corepack` está disponível (use `-SkipSkills` para pular). Revise [install.ps1](../../scripts/install.ps1) antes de executar.

Reinicie o Fiddler Classic após a instalação. Na primeira abertura, o Fiddler pode pedir confirmação para dois arquivos de extensão não verificados (`FiddlerClassicCLI.Bridge.dll` e `FiddlerClassicCLI.Protocol.dll`). Permita os arquivos e verifique a conexão:

```powershell
# Verificar instalação do Fiddler, arquivos da extensão e conexão local
fiddler-classic-cli doctor

# Mostrar estado de captura do Fiddler e contagem atual de sessões
fiddler-classic-cli status
```

Consulte [instalação](./installation.md) para instalação offline, caminhos personalizados e verificação com `gh attestation verify`.

## Início rápido

Capturar e inspecionar tráfego:

```powershell
# Abrir o Fiddler Classic sem anexar ao proxy do sistema
fiddler-classic-cli app open

# Anexar o Fiddler Classic ao proxy do sistema Windows
fiddler-classic-cli capture start

# Listar sessões capturadas correspondentes a um host
fiddler-classic-cli sessions list --host example.test

# Mostrar metadados e cabeçalhos ordenados da sessão 1
fiddler-classic-cli sessions show 1

# Salvar o corpo bruto da resposta da sessão 1 em disco
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Desconectar o Fiddler Classic do proxy do sistema Windows
fiddler-classic-cli capture stop
```

Filtrar falhas e acompanhar tráfego novo:

```powershell
# Listar até 20 sessões abortadas ou HTTP 400+ de um host
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# Resumir contagens, tamanhos e tempos das sessões sem ler corpos
fiddler-classic-cli sessions list --host api.example.test --summary

# Transmitir as próximas 5 sessões POST concluídas em JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

Repetir, comparar e exportar sessões:

```powershell
# Repetir a sessão 42 sem cabeçalhos condicionais e aguardar a conclusão
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Comparar metadados, cabeçalhos, tempos e hashes de corpo de duas sessões
fiddler-classic-cli sessions diff 41 42

# Exportar a sessão 42 como comando cURL
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# Exportar sessões correspondentes como arquivo HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

Simular um endpoint com o AutoResponder:

```powershell
# Adicionar uma regra retornando HTTP 200 para uma URL exata
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Stub local"

# Ativar o AutoResponder deixando requisições sem correspondência irem para a rede
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

Pausar e alterar uma requisição em tempo real com um breakpoint:

```powershell
# Armar um breakpoint de requisição de uso único retido por até 60 segundos
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Aguardar até 30 segundos por uma requisição correspondente pausada
fiddler-classic-cli breakpoints wait --timeout 30

# Adicionar um cabeçalho e substituir o corpo do breakpoint pausado bp-1
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# Retomar o breakpoint pausado bp-1
fiddler-classic-cli breakpoints resume bp-1
```

Mais exemplos estão na [referência da CLI](./cli.md).

## Comandos

Execute `fiddler-classic-cli` ou qualquer subcomando sem argumentos para exibir a ajuda. Adicione `--json` para saída estruturada ou `--locale <locale>` (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) para definir o idioma em uma única chamada.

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

Comportamento principal:

- `sessions list` retorna 100 sessões por padrão (máx. 1.000), e `--summary` agrega contagens, tamanhos e tempos sem ler cabeçalhos ou corpos.
- `sessions show` exibe metadados e cabeçalhos na ordem original sem ler corpos.
- `sessions body` e `sessions websocket ... get` transmitem bytes brutos; `--output -` escreve apenas os bytes de payload em stdout.
- `sessions export` gera `curl`, `raw-http` ou `har`.
- `app open` inicia o Fiddler com `-noattach`; `app close` e `app restart` solicitam o fechamento normal da janela após confirmação.
- Comandos destrutivos exigem confirmação (`--yes` em execução não interativa).

Consulte a [referência da CLI](./cli.md) para flags, filtros e códigos de saída.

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

Execute um servidor loopback em primeiro plano (sempre exige um token bearer obtido com `config token show`):

```powershell
fiddler-classic-cli mcp http
```

Ou execute o listener persistente do daemon (desativado e restrito a loopback por padrão):

```powershell
# Configurar o listener gerenciado MCP HTTP em loopback na porta 8877
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# Iniciar o listener gerenciado MCP HTTP
fiddler-classic-cli mcp service enable

# Criar uma credencial de cliente nomeado e exibir seu token bearer uma única vez
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### Ferramentas

- Inspeção: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Ações: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Breakpoints: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

As ferramentas de payload retornam blocos de 64 KiB separadamente dos metadados.

## Painel no Fiddler

A extensão adiciona uma aba `Fiddler Classic CLI` dentro do Fiddler Classic (`Tools -> Fiddler Classic CLI`) para gerenciar o listener persistente MCP HTTP, clientes autorizados, conexões ativas, pipes nomeados, idioma e política de encerramento do daemon.

![Aba MCP no painel do Fiddler Classic CLI](../images/gui-mcp-tab.webp)

![Aba Opções no painel do Fiddler Classic CLI](../images/gui-settings-tab.webp)

Consulte o [guia do painel no Fiddler](./gui.md) para ver todos os controles das abas `MCP`, `Pipes nomeados` e `Opções`.

## Skills

Uma skill de agente está disponível em [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md). O `install.ps1` a instala automaticamente quando `pnpx`, `pnpm`, `npx` ou `corepack` está no `PATH` (use `-SkipSkills` para pular), ou você pode instalá-la diretamente:

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## Segurança

O tráfego capturado nunca é censurado ou modificado, portanto a saída pode conter senhas, cookies e tokens. Trate stdout, exportações e arquivos SAZ como dados sensíveis.

- IPC local e tokens salvos são restritos ao usuário atual do Windows.
- Vinculações remotas MCP HTTP e autenticação anônima `none` exigem confirmação explícita.
- `capture start|stop` apenas alterna o proxy do sistema Windows e nunca instala ou confia em certificados.

Veja [SECURITY.md](./SECURITY.md) para a política de segurança e [PRIVACY.md](./PRIVACY.md) para detalhes de privacidade.

## Documentação

- [Instalação](./installation.md)
- [Painel no Fiddler](./gui.md)
- [Referência da CLI](./cli.md)
- [Tipos de recursos](./feature-types.md)
- [Guia de contribuição](./CONTRIBUTING.md)

## Compilação

Requer o SDK .NET 10 e uma instalação local do Fiddler Classic (`-p:FiddlerInstallDir="C:\path\to\Fiddler"` se estiver fora do caminho padrão):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Instale a compilação local com `./scripts/install-local.ps1`.

## Licença

Copyright 2026 SpecterShell. [Licença Apache 2.0](../../LICENSE).
