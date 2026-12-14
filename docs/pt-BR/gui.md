# Painel no Fiddler

[English](../en/gui.md) | [简体中文](../zh-Hans/gui.md) | [繁體中文](../zh-Hant/gui.md) | [日本語](../ja/gui.md) | [한국어](../ko/gui.md) | [Deutsch](../de/gui.md) | [Français](../fr/gui.md) | [Español](../es/gui.md) | **Português (Brasil)** | [Русский](../ru/gui.md) | [Italiano](../it/gui.md) | [Polski](../pl/gui.md) | [Türkçe](../tr/gui.md) | [Čeština](../cs/gui.md)

Após a instalação, a extensão adiciona uma aba `Fiddler Classic CLI` dentro do Fiddler Classic (também disponível em `Tools -> Fiddler Classic CLI`). Ela gerencia o daemon persistente e o listener MCP HTTP em três subabas: `MCP`, `Pipes nomeados` e `Opções`.

## MCP

![Aba MCP no painel do Fiddler Classic CLI](../images/gui-mcp-tab.webp)

Configure o listener gerenciado MCP HTTP, copie URLs de endpoint e gerencie clientes e conexões ativas:

- **Ativar MCP HTTP**: inicia ou para o listener MCP HTTP hospedado no daemon. Acesso remoto, desativação de autenticação e desconexão de clientes ativos pedem confirmação.
- **Vincular**: seleciona em quais endereços locais o listener escuta:
  - `Loopback`: vincula apenas a `127.0.0.1` (padrão).
  - `Todos`: vincula ao loopback e a todas as interfaces IPv4 locais ativas.
  - `Selecionados`: permite escolher até 16 adaptadores IPv4 locais na lista (endereços salvos continuam listados mesmo quando um adaptador estiver indisponível).
- **Porta**: porta TCP do listener (`1` a `65535`, padrão `8877`).
- **Aplicar / Descartar / Atualizar**: salva alterações pendentes do listener (reiniciando-o se estiver ativo), reverte edições não salvas ou atualiza status, clientes e conexões. Alterações pendentes precisam ser aplicadas ou descartadas antes de ativar o MCP HTTP.
- **Endereços MCP**: exibe a URL de loopback copiável e, quando vinculado além do loopback, URLs IPv4 de LAN copiáveis.
- **Clientes autorizados**: lista o token padrão da CLI e clientes nomeados com data de criação, último uso e contagem de conexões ativas.
  - `Autorizar cliente`: cria um cliente nomeado (`1` a `64` caracteres) e exibe seu token bearer uma única vez.
  - `Revogar`: revoga o cliente selecionado e desconecta suas conexões ativas.
  - `Rotacionar token`: substitui o token bearer padrão da CLI e desconecta clientes que o utilizam.
- **Conexões ativas**: lista conexões abertas de transporte HTTP com endpoint remoto, estado de autorização (`autorizado`, `anônimo`, `pendente`, `rejeitado` ou `misto`), nomes de clientes, carimbos de data/hora, contagem de requisições e a ação `Desconectar`.

## Pipes nomeados

![Aba Pipes nomeados no painel do Fiddler Classic CLI](../images/gui-named-pipes-tab.webp)

Diagnósticos somente leitura para IPC local:

- **Ponte**: mostra o estado do listener da ponte (`Escutando`, `Iniciando`, `Tentando novamente`, `Parado` ou `Indisponível`) e o caminho copiável do pipe nomeado.
- **Daemon**: mostra se o pipe do daemon da CLI está respondendo, o caminho copiável do pipe nomeado e o ID de processo do daemon (`PID`).
- **Protocolos**: exibe as versões de protocolo dos pipes nomeados da ponte e do daemon.
- **Acesso**: confirma que os pipes nomeados são restritos somente ao usuário atual do Windows.
- **Atualizar pipes**: verifica o status dos pipes sem iniciar o daemon nem alterar configurações do listener.

## Opções

![Aba Opções no painel do Fiddler Classic CLI](../images/gui-settings-tab.webp)

Configure idioma, padrões de inicialização e autenticação do MCP e ciclo de vida do daemon:

- **Idioma**: seleciona `Sistema` ou qualquer um dos 14 idiomas suportados (`English`, `简体中文`, `繁體中文`, `日本語`, `한국어`, `Deutsch`, `Français`, `Español`, `Português (Brasil)`, `Русский`, `Italiano`, `Polski`, `Türkçe`, `Čeština`). `Aplicar idioma` salva `Locale` em `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` e atualiza o painel imediatamente sem alterar o idioma da interface do Fiddler Classic.
- **Opções MCP**:
  - `Início`: define se o MCP HTTP inicia como `Ativado`, `Desativado` ou no `Último estado` ao carregar o Fiddler ou iniciar o daemon.
  - `Autenticação`: seleciona `Apenas não loopback` (padrão: conexões com loopback nas duas pontas dispensam token bearer, enquanto as demais exigem token), `Exigir para todos` (também autentica conexões loopback) ou `Sem autenticação` (concede acesso MCP total a qualquer cliente alcançável). Desative o MCP HTTP antes de mudar o modo de autenticação.
  - `Salvar opções` / `Descartar opções`: persiste ou reverte alterações de inicialização e autenticação.
- **Daemon**:
  - Exibe o estado atual do daemon, o tempo ocioso e a contagem de operações ativas.
  - `Encerrar`: escolhe `Nunca` (mantém em execução até ser parado manualmente) ou `Ocioso` (encerra após o período de inatividade configurado quando não há trabalho de CLI nem requisições MCP ativas).
  - `Ocioso (min)`: tempo limite de inatividade em minutos (`1` a `10080`, padrão `30`) usado com `Ocioso`.
  - `Salvar política` / `Descartar política`: salva ou reverte alterações na política de encerramento.
  - `Iniciar daemon` / `Parar daemon`: inicia ou reconecta ao daemon, ou para o daemon e o MCP HTTP após confirmação, mantendo o Fiddler aberto e as opções salvas intactas.
- **Versões**: exibe as versões instaladas do Fiddler Classic, da extensão da ponte, dos protocolos de comunicação, do host CLI configurado e do daemon em execução.
- **Documentação**: abre o repositório no GitHub e a documentação localizada para o idioma ativo do painel.
