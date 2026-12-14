# Tipos de recursos

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | **Português (Brasil)** | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Cada recurso público do Fiddler Classic CLI é classificado conforme quanto do seu comportamento vem do próprio Fiddler Classic em comparação ao código do host.

## Tipos

| Tipo | Significado |
| --- | --- |
| `Native` | Chama o Fiddler Classic diretamente e deixa correspondência, regras, repetição, arquivamento ou comportamento de proxy a cargo do Fiddler. |
| `Native adapter` | Envolve um recurso do Fiddler Classic com IDs estáveis, leituras em blocos, tempos limite ou saída estruturada sem substituir o motor subjacente. |
| `Custom` | Implementa análise somente leitura ou formatação de exportação sobre dados brutos capturados pelo Fiddler Classic. |
| `Hybrid` | Combina um gancho ou ação nativa do Fiddler com orquestração, filtragem ou espera limitada no lado do host. |
| `Host` | Executa fora do Fiddler Classic (CLI, daemon, servidores MCP, instalador, configuração ou controle de processo). |

## Matriz

| Área | Tipo | Observações |
| --- | --- | --- |
| Captura por proxy (`capture start`, `capture stop`) | `Native` | Alterna diretamente a conexão do Fiddler Classic ao proxy do sistema. |
| Arquivos SAZ (`sessions save`, `sessions load`) | `Native` | Usa o suporte de leitura e gravação SAZ do Fiddler Classic. |
| Repetição e envio de requisições (`sessions replay`, `request send`) | `Native` | Enfileira requisições pelo Fiddler Classic; `--wait` adiciona espera limitada (`Hybrid`). |
| Regras do AutoResponder e arquivos `.farx` | `Native adapter` | Delega avaliação de regras e E/S `.farx` ao Fiddler Classic expondo IDs de regra estáveis. |
| Breakpoints (`breakpoints *`) | `Hybrid` | Usa ganchos de requisição/resposta do Fiddler Classic com retenção limitada, filtros de gatilho e modificação remota. |
| Listagem de sessões, detalhes, corpos brutos, WebSockets | `Native adapter` | Captura instantâneos do estado das sessões do Fiddler com paginação limitada e leitura em blocos de bytes brutos. |
| Monitoramento de sessões (`sessions watch`, `wait_for_network_request`) | `Hybrid` | Aguarda eventos de conclusão de sessão do Fiddler com filtros e tempos limite. |
| Resumo, comparação e exportação (`curl`, `raw-http`, `har`) | `Custom` | Calcula agregações, diferenças e arquivos de exportação a partir de evidências capturadas sem modificação. |
| Controle do aplicativo Fiddler (`app detect`, `open`, `close`, `restart`) | `Host` | Inspeciona, inicia (`-noattach`) e fecha normalmente processos do Fiddler do usuário atual. |
| Instalação da ponte, daemon, MCP stdio/HTTP, config, `doctor` | `Host` | Gerencia arquivos locais da extensão, ciclo de vida do daemon, transportes MCP, tokens, idioma e diagnósticos. |
| Painel no Fiddler (`MCP`, `Pipes nomeados`, `Opções`) | `Hybrid` | Hospedado dentro do Fiddler Classic e comunica-se com o daemon local para status e opções. |

## Testes ao vivo

O `dotnet test` padrão executa sem iniciar ou modificar o Fiddler Classic. Testes de integração ao vivo com o Fiddler são opcionais via variáveis de ambiente e restauram o estado original ao final:

| Variável de ambiente | Escopo |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | Verificações somente leitura contra uma instância do Fiddler Classic em execução. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | Testes ao vivo de repetição, envio, AutoResponder e breakpoints. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | Testes ao vivo de limpeza e remoção de sessões. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | Testes ao vivo de alternância do proxy do sistema. |
| `FIDDLER_CLASSIC_PIPE_NAME` | Nome de pipe opcional para testes isolados. |
