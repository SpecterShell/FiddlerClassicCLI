# Aviso de privacidade

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | **Português (Brasil)** | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## Telemetria

O Fiddler Classic CLI não coleta telemetria, análises, métricas de uso ou relatórios de falha.

## Dados locais

Todos os arquivos gravados pelo Fiddler Classic CLI permanecem na sua máquina dentro do perfil do usuário atual do Windows:

| Caminho | Conteúdo |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | Configurações MCP HTTP, preferência de idioma (`Locale`: `system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` ou `cs`), token bearer padrão, hashes SHA-256 de tokens de clientes nomeados e política de encerramento do daemon. |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Caminho e versão da CLI instalada usados pelo painel do Fiddler. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | Executável instalado `fiddler-classic-cli.exe`. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | Assemblies implantados `FiddlerClassicCLI.Bridge.dll` e `FiddlerClassicCLI.Protocol.dll`. |

Exportações (`sessions export`, `sessions body`, `sessions websocket ... get`), arquivos (`sessions save`), backups de regras (`autoresponder rules save`) e relatórios de diagnóstico (`doctor --output`) são gravados apenas nos caminhos especificados explicitamente por você.

## Tráfego capturado

As sessões capturadas permanecem dentro do Fiddler Classic até que você as inspecione, exporte ou salve.

- O Fiddler Classic CLI nunca censura nem altera cabeçalhos, corpos, cookies, tokens ou quadros WebSocket capturados.
- O daemon em segundo plano mantém apenas metadados mínimos de conexões ativas na memória e nunca grava URLs, cabeçalhos, tokens ou corpos capturados em disco.
- Ao conectar um cliente MCP (como um agente de programação de IA), quaisquer metadados de sessão, cabeçalhos ou blocos de payload retornados pelas ferramentas MCP são compartilhados com esse cliente e com o provedor de modelo ou serviço utilizado por ele.

## Chamadas de rede

O Fiddler Classic CLI não faz requisições de rede em segundo plano por conta própria. Conexões externas ocorrem apenas nestes casos:

- Executar `scripts/install.ps1` baixa `fiddler-classic-cli.exe` (e o texto localizado do instalador quando executado de forma independente) do GitHub. Salvo se `-SkipSkills` for passado, também executa `pnpx`, `pnpm`, `npx` ou `corepack` para invocar a CLI de terceiros `skills`, que acessa o npm e o GitHub e segue sua própria política de privacidade.
- Executar `request send` ou `sessions replay` envia tráfego pelo Fiddler Classic para as URLs de destino que você escolher.
- Ativar vinculações remotas do `mcp service` expõe um listener HTTP nas interfaces configuradas por você.
- O Fiddler Classic em si é um produto separado da Progress Telerik, com sua própria política de privacidade e verificações de atualização.

## Diagnósticos

`doctor --output` grava um arquivo JSON contendo apenas metadados com versões, recursos, estado do listener e mensagens de erro fixas. Ele exclui tráfego capturado, tokens, nomes de clientes, endereços LAN, caminhos locais e texto bruto de exceções. Revise o arquivo antes de compartilhá-lo publicamente.

## Remoção de dados

1. Pare o daemon (`fiddler-classic-cli daemon stop`) e desinstale a extensão (`fiddler-classic-cli bridge uninstall --yes`).
2. Exclua `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` e `%LOCALAPPDATA%\FiddlerClassicCLI`.
3. Exclua quaisquer arquivos `.saz`, `.farx`, de exportação ou de diagnóstico que você salvou.

## Contato

Para dúvidas sobre privacidade ou segurança, abra uma [issue no GitHub](https://github.com/SpecterShell/FiddlerClassicCLI/issues) ou use o [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) para relatos sensíveis.
