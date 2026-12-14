# Política de segurança

[English](../../SECURITY.md) | [简体中文](../zh-Hans/SECURITY.md) | [繁體中文](../zh-Hant/SECURITY.md) | [日本語](../ja/SECURITY.md) | [한국어](../ko/SECURITY.md) | [Deutsch](../de/SECURITY.md) | [Français](../fr/SECURITY.md) | [Español](../es/SECURITY.md) | **Português (Brasil)** | [Русский](../ru/SECURITY.md) | [Italiano](../it/SECURITY.md) | [Polski](../pl/SECURITY.md) | [Türkçe](../tr/SECURITY.md) | [Čeština](../cs/SECURITY.md)

## Relato

Relate problemas de segurança de forma privada usando o [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new).

Não abra issues públicas para suspeitas de vulnerabilidades e nunca anexe tráfego real capturado, tokens, cookies ou arquivos SAZ/FARX. Inclua uma reprodução mínima usando dados sintéticos.

## Escopo

As correções de segurança visam o lançamento mais recente do Fiddler Classic CLI no Windows x64 com Fiddler Classic 5.x e 6.x.

O Fiddler Classic, sua extensão, a CLI e o daemon em segundo plano executam com os privilégios do usuário atual do Windows. Canais IPC locais, configurações salvas e tokens armazenados são restritos a esse usuário, e tokens de clientes nomeados são armazenados apenas como hashes SHA-256. Outro processo em execução com o mesmo usuário do Windows pode acessar os mesmos arquivos e endpoints locais; este projeto não isola malware do mesmo usuário.

## Dados capturados

Sessões do Fiddler frequentemente contêm senhas, cookies, chaves de API e dados pessoais. O Fiddler Classic CLI retorna cabeçalhos, corpos e quadros WebSocket capturados exatamente como foram capturados, sem censurá-los ou modificá-los.

- Trate saída do terminal, transcrições MCP, exportações (`curl`, `raw-http`, `har`) e arquivos SAZ/FARX como dados sensíveis.
- `sessions list --summary` omite cabeçalhos e corpos, mas ainda inclui nomes de host e contagens.
- `doctor --output` grava um relatório somente de metadados (versões, recursos, estado do listener e mensagens de erro fixas) sem tráfego, tokens, nomes de clientes, IPs LAN ou caminhos locais. Revise o arquivo antes de compartilhar.

## MCP HTTP

Existem dois listeners HTTP:

- `mcp http` (primeiro plano): sempre restrito a loopback e sempre exige token bearer.
- `mcp service` (gerenciado pelo daemon): desativado e restrito a loopback por padrão, com `--authentication non-loopback`.

Modos de autenticação para `mcp service`:

| Modo | Comportamento |
| --- | --- |
| `required` | Toda requisição deve incluir um token bearer válido. |
| `non-loopback` | Padrão. Dispensa verificação de token apenas quando os IPs local e remoto do socket são loopback. |
| `none` | Dispensa verificação de token para todos os clientes alcançáveis. Exige confirmação. |

Regras principais:

- Cabeçalhos `Host`, `Forwarded` e `X-Forwarded-For` nunca concedem a isenção `non-loopback`; requisições para um IP LAN exigem token mesmo vindas da mesma máquina.
- Com `non-loopback` ou `none`, outras contas do Windows na mesma máquina e proxies reversos locais conectados via loopback podem acessar o listener com permissão MCP total. Use `required` em máquinas compartilhadas ou atrás de relays locais.
- Vinculações remotas (`all` ou endereços `selected` fora de loopback) usam HTTP sem criptografia e exigem confirmação explícita. Qualquer observador no caminho de rede pode ler o tráfego e reutilizar tokens bearer.
- Ambos os listeners HTTP rejeitam toda requisição com cabeçalho `Origin` de navegador (HTTP 403), mesmo com credenciais válidas. Requisições anônimas também exigem cabeçalho `Host` correspondente ao endereço e porta do socket receptor (ou `localhost` em loopback) para bloquear DNS rebinding.
- Pare `mcp service` antes de alterar seu modo de vinculação, porta ou modo de autenticação. Revogar o token de um cliente rejeita novas requisições imediatamente e desconecta as conexões HTTP gerenciadas ativas desse cliente.
- Metadados do cliente (`clientInfo` e capacidades) não são confiáveis e nunca concedem autorização.

## Acesso local

- `capture start` e `capture stop` apenas conectam ou desconectam o Fiddler Classic como proxy do sistema Windows. Parar a captura não bloqueia clientes roteados diretamente para a porta de proxy do Fiddler.
- Este projeto nunca gera, instala ou confia em certificados TLS, e nunca edita regras do Firewall do Windows ou rotas de rede. A descriptografia HTTPS é configurada somente no Fiddler Classic.
- `scripts/install.ps1` verifica o resumo SHA-256 do ativo do GitHub antes de executar `fiddler-classic-cli.exe` (e exige uma entrada correspondente em `SHA256SUMS` para instalações locais via ZIP). Salvo se `-SkipSkills` for definido, ele invoca o primeiro executável disponível entre `pnpx`, `pnpm`, `npx` ou `corepack` no `PATH` para instalar a skill de agente. Execute apenas lançamentos e scripts de fontes confiáveis.

## Alterações de tráfego

- Regras do AutoResponder são repassadas diretamente ao Fiddler Classic. Ações nativas podem redirecionar, atrasar, descartar, sintetizar respostas ou ler arquivos acessíveis ao usuário atual do Windows. Revise regras propostas por agentes antes de ativá-las.
- Breakpoints pausam e editam requisições ou respostas ao vivo antes do encaminhamento. Armações gerenciadas são de uso único por padrão e liberam o tráfego pausado após um tempo limite de retenção; pausas manuais definidas no Fiddler não têm limite da ponte.
- Operações destrutivas (`app close|restart`, limpar sessões ou regras, remover regras, sobrescrever SAZ/FARX/exportações, abortar breakpoints, revogar tokens, desconectar clientes e ativar HTTP remoto ou sem autenticação) exigem confirmação explícita (`--yes` na CLI ou o argumento de confirmação no MCP).
- `app close` e `app restart` verificam a propriedade do processo do usuário atual, solicitam o fechamento normal da janela e nunca encerram o Fiddler à força nem descartam diálogos nativos.
- `daemon stop` e o encerramento por inatividade do daemon não revogam tokens nem desativam políticas de inicialização HTTP salvas; desative o serviço gerenciado ou revogue credenciais para encerrar o acesso.
