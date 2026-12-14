# Referência da CLI

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | **Português (Brasil)** | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

## Fundamentos

Execute `fiddler-classic-cli` ou qualquer subcomando sem argumentos para exibir a ajuda. Passe `--version` para ver a versão instalada.

Opções globais funcionam em qualquer comando:

- `--json`: grava JSON estruturado em stdout (erros permanecem em JSON em inglês).
- `--locale <locale>`: substitui o idioma da saída humana para um único comando (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`).

Fluxos de saída:

- stdout carrega apenas a saída declarada (tabelas humanas, `--json`, bytes brutos com `--output -` ou `mcp stdio`).
- stderr carrega erros e diagnósticos.
- Valores de argumento iniciados por `@` permanecem literais (arquivos de resposta são desativados).
- Comandos destrutivos exigem confirmação; passe `--yes` (`-y`) em scripts.
- stdout redirecionado e `NO_COLOR` renderizam tabelas ASCII simples; terminais estreitos alternam para registros verticais empilhados.

## Idioma

Configure o idioma de exibição (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` ou `cs`) salvo no campo `Locale` de `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` tanto para a CLI quanto para o painel no Fiddler.

```powershell
# Mostrar o idioma de exibição salvo e o ativo
fiddler-classic-cli config locale show

# Salvar português do Brasil como idioma padrão
fiddler-classic-cli config locale set pt-BR

# Substituir o idioma de exibição em um único comando
fiddler-classic-cli status --locale en
```

## Diagnóstico

Inspecione a instalação local do Fiddler Classic, a saúde da conexão e o estado de captura.

```powershell
# Executar todas as verificações locais de ambiente e conexão
fiddler-classic-cli doctor

# Gravar um relatório de diagnóstico apenas com metadados, sem tráfego nem tokens
fiddler-classic-cli doctor --output report.json

# Mostrar estado de captura ativo, porta do proxy e contagem de sessões
fiddler-classic-cli status
```

## Aplicativo Fiddler

Gerencie processos do Fiddler Classic do usuário atual sem encerramento forçado e sem fechar diálogos nativos.

```powershell
# Listar executáveis instalados do Fiddler Classic e processos em execução
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# Iniciar o Fiddler Classic com -noattach
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# Solicitar fechamento normal da janela de um processo do Fiddler Classic
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Fechar e reabrir o Fiddler Classic com -noattach
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## Captura

Alterne a captura pelo proxy do sistema Windows no Fiddler Classic sem instalar ou confiar em certificados.

```powershell
# Anexar o Fiddler Classic ao proxy do sistema Windows
fiddler-classic-cli capture start

# Desconectar o Fiddler Classic do proxy do sistema Windows
fiddler-classic-cli capture stop
```

## Sessões

Inspecione, acompanhe, repita, arquive e gerencie sessões HTTP(S) capturadas e quadros WebSocket. Payloads nunca são decodificados ou censurados, e caminhos `.saz` devem ser absolutos.

```powershell
# Listar sessões capturadas ou agregar contagens, tamanhos e tempos (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# Acompanhar novas sessões concluídas até tempo limite ou contagem
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# Mostrar metadados e cabeçalhos ordenados da sessão sem ler corpos
fiddler-classic-cli sessions show <session-id>

# Gravar o corpo bruto de requisição ou resposta em arquivo ou stdout (-)
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# Comparar metadados, cabeçalhos, tempos e hashes de corpo de duas sessões
fiddler-classic-cli sessions diff <left-id> <right-id>

# Limpar todas as sessões do Fiddler Classic
fiddler-classic-cli sessions clear --yes

# Remover IDs específicos de sessão do Fiddler Classic
fiddler-classic-cli sessions remove --ids 1 2 --yes

# Salvar todas ou sessões selecionadas em um arquivo SAZ
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# Carregar sessões de um arquivo SAZ no Fiddler Classic
fiddler-classic-cli sessions load <absolute-path.saz>

# Repetir uma sessão capturada pelo Fiddler Classic
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# Listar quadros WebSocket capturados em uma sessão de túnel
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# Gravar o payload bruto de um quadro WebSocket em arquivo ou stdout (-)
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Exemplos:

```powershell
# Encontrar respostas de API lentas e com falha
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# Inspecionar metadados e cabeçalhos da sessão 42
fiddler-classic-cli sessions show 42

# Salvar o corpo bruto da resposta da sessão 42 em disco
fiddler-classic-cli sessions body 42 --direction response --output response.json

# Transmitir os bytes brutos da resposta da sessão 42 para stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# Acompanhar as próximas 3 requisições POST concluídas em JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# Repetir a sessão 42 sem cabeçalhos condicionais e aguardar a conclusão
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Comparar a sessão original com a repetida
fiddler-classic-cli sessions diff 42 43

# Salvar sessões selecionadas em um arquivo SAZ
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# Listar os primeiros 20 quadros WebSocket da sessão 50
fiddler-classic-cli sessions websocket 50 list --limit 20

# Exportar o payload do quadro 0 da sessão 50
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## Filtros

Opções de filtro compartilhadas por `sessions list`, `sessions watch` e exportação HAR em `sessions export`:

| Opção | Significado |
| --- | --- |
| `--min-id`, `--max-id` | Limites inclusivos de ID de sessão (`list` e `export` HAR). |
| `--method` | Método HTTP exato. |
| `--host` | Substring do host. |
| `--url` | Substring da URL completa. |
| `--status` | Código de status HTTP exato. |
| `--content-type` | Substring do `Content-Type` da resposta. |
| `--process` | Substring do processo cliente. |
| `--header-name`, `--header-value` | Nome exato do cabeçalho / substring do valor (requisição ou resposta). |
| `--min-duration-ms`, `--max-duration-ms` | Faixa de duração em milissegundos. |
| `--protocol` | String exata de protocolo (por exemplo `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | Faixa combinada de bytes dos corpos de requisição e resposta. |
| `--errors-only`, `--successful-only` | Apenas sessões abortadas ou HTTP 400+, ou excluí-las (mutuamente exclusivos). |
| `--body-contains` | Substring UTF-8 exata dentro de um prefixo limitado do corpo. |
| `--body-direction` | Lado da busca no corpo: `request` ou `response` (padrão `response`). |
| `--body-search-bytes` | Máximo de bytes de prefixo pesquisados por sessão (padrão 65.536, máx. 1.048.576). |

## Exportações

Exporte tráfego capturado em `curl`, `raw-http` ou HAR 1.2 sem censurar cabeçalhos nem corpos.

```powershell
# Exportar uma sessão como comando cURL ou requisição HTTP bruta
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# Exportar sessões filtradas como arquivo HAR 1.2
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Exemplos:

```powershell
# Imprimir o comando cURL da sessão 42 em stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# Salvar a requisição HTTP bruta exata da sessão 42
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Exportar até 50 sessões correspondentes para um arquivo HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# Exportar uma única sessão em HAR 1.2 usando limites inclusivos de ID
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## Requisições

Envie requisições `http://` ou `https://` pelo Fiddler Classic (`--body` e `--body-file` são mutuamente exclusivos, máx. 4 MiB).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Exemplos:

```powershell
# Enviar uma requisição GET e aguardar a sessão capturada
fiddler-classic-cli request send https://api.example.test/health --wait

# Enviar uma requisição POST JSON com corpo inline
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# Enviar um arquivo binário com PUT
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Gerencie chaves globais e regras ordenadas do AutoResponder do Fiddler Classic (máx. 5.000 regras, avaliadas diretamente pelo Fiddler).

```powershell
# Mostrar opções do AutoResponder e contagem de regras
fiddler-classic-cli autoresponder status

# Atualizar opções globais do AutoResponder
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# Listar regras na ordem de avaliação
fiddler-classic-cli autoresponder rules list

# Adicionar uma regra de correspondência/ação
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# Atualizar campos de uma regra existente
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# Mover uma regra para um índice baseado em zero
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# Remover uma única regra
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# Limpar todas as regras do AutoResponder
fiddler-classic-cli autoresponder rules clear --yes

# Salvar todas as regras em um arquivo FARX
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# Carregar ou substituir regras de um arquivo FARX
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Exemplos:

```powershell
# Adicionar regra respondendo com arquivo local e 150 ms de latência
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Flags locais" --latency-ms 150

# Ativar o AutoResponder com passagem de requisições e latência por regra
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# Inspecionar regras ativas e seus IDs
fiddler-classic-cli autoresponder rules list

# Fazer backup de todas as regras do AutoResponder em um arquivo FARX
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## Breakpoints

Pause, edite, retome ou aborte tráfego ao vivo no Fiddler Classic (uso único por padrão, retenção padrão de 30s / máx. 300s, máx. 128 gatilhos e 128 pausas pendentes).

```powershell
# Mostrar gatilhos ativos e sessões pausadas no momento
fiddler-classic-cli breakpoints status

# Listar gatilhos de breakpoint ativos
fiddler-classic-cli breakpoints arms

# Armar um breakpoint de requisição ou resposta
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# Remover um gatilho ativo sem retomar sessões já pausadas
fiddler-classic-cli breakpoints disarm <arm-id>

# Listar breakpoints pausados no momento
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# Aguardar um novo breakpoint pausado após um cursor de sequência
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# Mostrar metadados e cabeçalhos de um breakpoint pausado
fiddler-classic-cli breakpoints show <breakpoint-id>

# Modificar uma requisição ou resposta pausada antes de retomar
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# Retomar uma sessão pausada
fiddler-classic-cli breakpoints resume <breakpoint-id>

# Abortar uma sessão pausada
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Exemplos:

```powershell
# Armar um breakpoint de requisição de uso único para chamadas POST
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Aguardar até 30 segundos por uma requisição correspondente pausada
fiddler-classic-cli breakpoints wait --timeout 30

# Inspecionar a requisição pausada
fiddler-classic-cli breakpoints show bp-1

# Injetar um cabeçalho e remover If-None-Match
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# Retomar a requisição modificada
fiddler-classic-cli breakpoints resume bp-1

# Armar um breakpoint de resposta em HTTP 500
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# Aguardar a resposta 500 pausar
fiddler-classic-cli breakpoints wait --timeout 30

# Substituir o status e o corpo da resposta
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# Retomar a resposta modificada
fiddler-classic-cli breakpoints resume bp-2
```

## Daemon

Controle o daemon em segundo plano que retransmite requisições e hospeda o HTTP gerenciado (encerramento automático padrão `never`; `idle` aceita de `1` a `10080` minutos).

```powershell
# Iniciar o daemon em segundo plano se não estiver em execução
fiddler-classic-cli daemon start

# Mostrar status do processo, pipe e política de encerramento do daemon
fiddler-classic-cli daemon status

# Parar o daemon em segundo plano e seu listener MCP HTTP
fiddler-classic-cli daemon stop

# Configurar política de encerramento automático por inatividade
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

Execute servidores MCP em primeiro plano via stdio ou HTTP em loopback (ferramentas de corpo e WebSocket retornam no máximo 64 KiB por chamada).

Servidor stdio em primeiro plano:

```powershell
fiddler-classic-cli mcp stdio
```

Servidor HTTP loopback em primeiro plano e gerenciamento de token:

```powershell
# Iniciar o servidor MCP HTTP loopback em primeiro plano
fiddler-classic-cli mcp http [--port 8877]

# Imprimir o token bearer HTTP padrão
fiddler-classic-cli config token show

# Gerar e salvar um novo token bearer HTTP padrão
fiddler-classic-cli config token rotate
```

Grupos de ferramentas MCP (36 ferramentas no total):

- Inspeção: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Ações: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Breakpoints: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## HTTP gerenciado

Gerencie o listener MCP HTTP controlado pelo daemon, clientes e conexões (desativado e loopback por padrão, `--authentication non-loopback`, sempre rejeita cabeçalhos `Origin` de navegador).

```powershell
# Mostrar status salvo e ativo do listener HTTP gerenciado
fiddler-classic-cli mcp service status

# Configurar modo de vinculação, endereços, porta, inicialização e autenticação
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# Ativar e iniciar o listener HTTP gerenciado
fiddler-classic-cli mcp service enable [--yes]

# Desativar e parar o listener HTTP gerenciado
fiddler-classic-cli mcp service disable [--yes]

# Listar clientes nomeados autorizados sem imprimir tokens
fiddler-classic-cli mcp clients list

# Autorizar um cliente nomeado e exibir seu token bearer uma única vez
fiddler-classic-cli mcp clients authorize --name "Local agent"

# Revogar um cliente nomeado e desconectar suas conexões ativas
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# Listar conexões HTTP gerenciadas ativas
fiddler-classic-cli mcp connections list

# Desconectar uma conexão HTTP gerenciada ativa
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Exemplo:

```powershell
# Exigir token bearer mesmo em loopback e iniciar automaticamente
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# Iniciar o listener HTTP gerenciado
fiddler-classic-cli mcp service enable

# Autorizar um cliente nomeado para automação
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## Exemplos de script

Combine `--json` com pipelines do PowerShell para automatizar a inspeção de sessões e breakpoints.

Inspecionar a sessão com falha mais recente:

```powershell
# Obter a sessão com erro mais recente em JSON
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # Imprimir cabeçalhos e metadados da sessão com falha
    fiddler-classic-cli sessions show $id
    # Salvar o corpo bruto da resposta para análise
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Reescrever dinamicamente uma requisição pausada:

```powershell
# Armar um breakpoint de requisição de uso único
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# Aguardar a próxima requisição pausada e ler seu ID de breakpoint
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # Adicionar um cabeçalho de rastreamento à requisição pausada
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # Retomar a requisição modificada
    fiddler-classic-cli breakpoints resume $id
}
```

## Códigos de saída

Códigos de saída de processo retornados por todos os comandos:

| Código | Significado |
| --- | --- |
| `0` | Sucesso ou exibição de ajuda. |
| `1` | Erro interno inesperado. |
| `2` | Argumentos inválidos, requisição inválida ou incompatibilidade de protocolo. |
| `3` | Fiddler Classic não está instalado. |
| `4` | Fiddler Classic, ponte ou daemon indisponível. |
| `5` | Operação rejeitada, item não encontrado, conflito ou confirmação ausente. |
| `6` | Tempo limite da operação esgotado. |
