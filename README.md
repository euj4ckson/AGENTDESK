# PC Home Agent

PC Home Agent e um assistente local para Windows em .NET 8 com C#. A base atual ja inclui app em bandeja, autostart, editor visual de configuracao, voz em pt-BR com wake phrase, deteccao de palmas com calibracao e acoes locais configuraveis.

- app desktop WPF com icone na bandeja do sistema
- inicializacao opcional com o Windows
- configuracao pela interface desktop com persistencia em JSON
- logs locais
- execucao de comandos configuraveis
- abertura de aplicativos, URLs e YouTube Music
- resposta falada do agente com voz do Windows
- Home Assistant por REST API e webhook
- MQTT para publicacao simples
- reconhecimento de voz em portugues do Brasil
- deteccao de palmas com microfone e calibracao inicial
- testes unitarios para configuracao, mapeamento, validacao, voz, palmas e smart home

## Arquitetura

Solucao:

- `src/PCHomeAgent.Core`: modelos, validacao, matcher de comandos, clap detector e executor de acoes
- `src/PCHomeAgent.Infrastructure`: persistencia JSON, logs, autostart do Windows, handlers concretos, voz Windows, captura de audio via NAudio e providers de smart home
- `src/PCHomeAgent.App`: app WPF, tray icon, painel simples de controle e coordenacao dos gatilhos em runtime
- `tests/PCHomeAgent.Tests`: testes unitarios iniciais

Separacao atual:

- inicializacao do sistema: `WindowsAutostartService`
- gerenciamento de comandos: `CommandMatcher`, `CommandDispatcher` e `CommandInputRouter`
- reconhecimento de voz: `IVoiceRecognitionService` e `WindowsSpeechRecognitionService`
- deteccao de palmas: `IAudioTriggerService`, `NaudioClapTriggerService` e `ClapSequenceDetector`
- execucao de acoes: `ActionExecutor` + handlers
- integracao com casa inteligente: `ISmartHomeProvider`, `HomeAssistantProvider`, `MqttSmartHomeProvider` e `SmartHomeCommandActionHandler`
- configuracao e UI: `JsonSettingsStore` + `MainWindowViewModel`

## O que ja funciona

- ler `config/agentsettings.json`
- validar configuracao basica
- salvar toggles de `agentEnabled` e `startWithWindows`
- editar apps de inicializacao, comandos, acoes, voz e smart home diretamente pela UI
- adicionar itens de inicializacao para executavel, site, busca Google e YouTube Music
- registrar e remover autostart usando Task Scheduler com fallback para `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`
- abrir aplicativo local
- abrir URL
- abrir YouTube Music por URL ou busca
- chamar Home Assistant por REST API com token em variavel de ambiente
- usar webhook do Home Assistant como fallback ou comando dedicado
- publicar mensagens MQTT
- executar apps de inicializacao com delay
- reconhecer comandos de voz em pt-BR com frase de ativacao
- responder por voz com TTS do Windows quando o comando tem `responseText`
- detectar 1, 2 ou 3 palmas com debounce e timeout
- calibrar automaticamente o threshold de palmas ao iniciar
- registrar no log cada palma detectada quando `testModeEnabled` estiver ativo
- enviar UI, voz e palmas pelo mesmo fluxo de dispatch de comandos
- tratar Home Assistant offline com erro claro e sem expor token
- visualizar logs recentes no painel
- testar comandos cadastrados pela UI

## Requisitos adicionais para voz

- Windows 10/11
- idioma e speech pack de `Portuguese (Brazil)` instalados no Windows
- microfone padrao configurado

Se o reconhecimento de voz nao iniciar, verifique `Configuracoes > Hora e idioma > Idioma e regiao` e confirme que o recurso de fala do portugues do Brasil esta instalado.

## Observacao sobre Alexa

O projeto nao depende de integracao direta com Alexa nesta primeira versao. Isso e proposital.

Controle direto da Alexa normalmente exige:

- skill
- autenticacao cloud
- fluxo de permissao
- manutencao de integracao

O caminho mais pratico para a V1 e usar o Home Assistant como ponte central de casa inteligente e deixar o agente chamar webhooks, REST ou MQTT via Home Assistant.

Existe um placeholder futuro em `alexa-skill/README.md`, mas nenhuma dependencia de Alexa entra no runtime atual.

## Requisitos

- Windows 10/11
- .NET SDK 8 ou superior instalado
- navegador padrao configurado
- microfone configurado como dispositivo padrao
- opcional: Google Chrome instalado no caminho usado no JSON

## Como rodar em desenvolvimento

1. Opcionalmente copie `config/.env.example` para `config/.env` e preencha os segredos locais.
2. Rode:

```powershell
dotnet build
dotnet run --project src/PCHomeAgent.App
```

Se o build falhar porque `PCHomeAgent.App` esta aberto e bloqueando os DLLs em `bin\Debug`, use:

```powershell
.\scripts\rebuild-app.ps1
```

Para compilar e abrir o app de novo em seguida:

```powershell
.\scripts\rebuild-app.ps1 -Run
```

Para iniciar minimizado e executar apps de startup:

```powershell
dotnet run --project src/PCHomeAgent.App -- --background --startup
```

Se o app for iniciado sem uma pasta `config` ao lado do executavel, ele cria automaticamente `config/agentsettings.json` com uma configuracao padrao.

Fluxo recomendado:

1. Abra o app.
2. Configure tudo nas abas `Inicializacao`, `Comandos`, `Voz e Audio` e `Smart Home`.
3. Clique em `Salvar tudo`.

O arquivo JSON continua existindo como persistencia, mas nao precisa mais ser editado manualmente no uso normal.

Na aba `Inicializacao`, o fluxo mais rapido agora e:

1. Clique em `Escolher executavel`.
2. Selecione o `.exe`, `.bat`, `.cmd` ou atalho `.lnk`.
3. O app preenche o nome automaticamente e sugere o proximo delay.
4. Ajuste argumentos so se precisar.

Tambem existem atalhos rapidos para `Abrir site`, `Busca Google`, `YouTube Music`, `Chrome`, `Discord` e `Spotify`.

Na aba `Voz e Audio`, use `Testar voz agora` para ouvir o TTS com a configuracao atual.

Para ouvir a mesma resposta pelo runner de testes:

```powershell
tests\PCHomeAgent.Tests\bin\Debug\net8.0-windows\PCHomeAgent.Tests.exe --voice-demo "Teste de voz do runner."
```

## Publicacao

Exemplo de publish para Windows x64:

```powershell
dotnet publish src/PCHomeAgent.App -c Release -r win-x64 --self-contained false
```

O executavel publicado deve ser distribuido junto da pasta `config`.

Se ela nao existir, o app cria uma configuracao minima na primeira execucao.

## Configuracao

Arquivo principal de persistencia:

- `config/agentsettings.json`

Exemplo de comando:

```json
{
  "name": "acender luz escritorio",
  "triggers": {
    "voice": [ "acender luz escritorio", "ligar luz do escritorio" ]
  },
  "actions": [
    {
      "type": "smartHomeCommand",
      "smartHome": {
        "provider": "homeAssistant",
        "domain": "light",
        "service": "turn_on",
        "entityId": "light.escritorio",
        "data": {
          "brightness_pct": "85"
        }
      }
    }
  ]
}
```

Exemplos de itens de inicializacao:

```json
[
  {
    "name": "Discord",
    "type": "openApp",
    "path": "C:\\Users\\Usuario\\AppData\\Local\\Discord\\Update.exe",
    "arguments": "--processStart Discord.exe",
    "enabled": true,
    "delaySeconds": 10
  },
  {
    "name": "Busca Google",
    "type": "openUrl",
    "url": "https://www.google.com/search?q=noticias+tecnologia",
    "enabled": true,
    "delaySeconds": 15
  },
  {
    "name": "Playlist Foco",
    "type": "openYouTubeMusic",
    "searchText": "playlist foco",
    "enabled": true,
    "delaySeconds": 20
  }
]
```

Exemplo para apagar luz:

```json
{
  "type": "smartHomeCommand",
  "smartHome": {
    "provider": "homeAssistant",
    "domain": "light",
    "service": "turn_off",
    "entityId": "light.escritorio"
  }
}
```

Exemplo para ativar cena:

```json
{
  "type": "smartHomeCommand",
  "smartHome": {
    "provider": "homeAssistant",
    "domain": "scene",
    "service": "turn_on",
    "entityId": "scene.relaxar"
  }
}
```

Exemplo para chamar automacao:

```json
{
  "type": "smartHomeCommand",
  "smartHome": {
    "provider": "homeAssistant",
    "domain": "automation",
    "service": "trigger",
    "entityId": "automation.ventilacao_noturna"
  }
}
```

Exemplo de webhook do Home Assistant:

```json
{
  "type": "smartHomeCommand",
  "smartHome": {
    "provider": "homeAssistant",
    "webhookUrl": "http://homeassistant.local:8123/api/webhook/modo_descanso",
    "payload": "{\"mode\":\"rest\"}",
    "contentType": "application/json"
  }
}
```

Exemplo de MQTT:

```json
{
  "type": "smartHomeCommand",
  "smartHome": {
    "provider": "mqtt",
    "topic": "home/escritorio/tomada/set",
    "payload": "ON"
  }
}
```

Exemplo de bloco de voz:

```json
{
  "homeAssistant": {
    "enabled": true,
    "baseUrl": "http://homeassistant.local:8123",
    "tokenEnvironmentVariable": "HOME_ASSISTANT_TOKEN",
    "apiTimeoutSeconds": 10,
    "webhookTimeoutSeconds": 10
  },
  "mqtt": {
    "enabled": true,
    "host": "localhost",
    "port": 1883,
    "clientId": "pc-home-agent",
    "keepAliveSeconds": 30,
    "usernameEnvironmentVariable": "MQTT_USERNAME",
    "passwordEnvironmentVariable": "MQTT_PASSWORD"
  },
  "smartHomeBridge": {
    "preferredBridge": "homeAssistant",
    "allowUnsafeOperationsWithoutConfirmation": false
  },
  "voice": {
    "enabled": true,
    "provider": "windowsSpeech",
    "recognitionCulture": "pt-BR",
    "wakePhrases": [ "assistente", "computador", "jarvis" ],
    "requireWakePhrase": true,
    "minimumConfidence": 0.68,
    "responsesEnabled": true,
    "responseVolume": 75
  }
}
```

Exemplo de bloco de palmas:

```json
{
  "clapDetection": {
    "enabled": true,
    "sensitivityThreshold": 0.22,
    "debounceMilliseconds": 250,
    "sequenceTimeoutMilliseconds": 900,
    "calibrationEnabled": true,
    "calibrationDurationSeconds": 3,
    "calibrationMultiplier": 1.8,
    "testModeEnabled": true
  }
}
```

Com `requireWakePhrase: true`, o comando precisa ser dito com a frase de ativacao, por exemplo:

- `assistente modo trabalho`
- `computador tocar musica relaxante`
- `jarvis modo descanso`

Com `testModeEnabled: true`, o log registra cada palma detectada e cada sequencia concluida. Nos primeiros segundos apos iniciar o agente, fique em silencio para a calibracao automatica produzir um threshold melhor.

## Smart Home

Prioridade atual do runtime:

1. Home Assistant REST API
2. Home Assistant webhook
3. MQTT
4. Alexa Smart Home Skill como etapa futura

Como funciona:

- `smartHomeCommand` tenta REST primeiro quando ha `domain` e `service`
- se o Home Assistant estiver offline e o mesmo bloco tiver `webhookUrl`, o provider tenta o webhook
- se a acao tambem trouxer `topic`, o handler pode cair para MQTT quando o provider anterior pedir fallback
- tokens e credenciais sao lidos apenas de variaveis de ambiente

Operacoes potencialmente sensiveis, como dominios `lock`, `alarm_control_panel`, `cover`, `garage_door` e `button`, ficam bloqueadas sem confirmacao. O runtime atual nao implementa fluxo de confirmacao em background, entao essas acoes so devem ser liberadas de forma consciente.

## Fluxo de comandos

UI, voz e palmas usam o mesmo caminho interno:

- `CommandMatcher` encontra o comando pelo gatilho
- `CommandInputRouter` envia a entrada para o mesmo dispatcher
- `CommandDispatcher` executa as acoes pelo `ActionExecutor`
- `IVoiceResponseService` fala o `responseText` quando o comando conclui com sucesso

Isso evita logica duplicada e mantem o comportamento consistente entre testes, interface e automacoes por audio.

## Seguranca

- nao coloque tokens no repositorio
- use `config/.env` ou variaveis de ambiente
- `config/.env` esta ignorado no Git
- a V1 nao executa PowerShell arbitrario nem `.bat`
- tokens de Home Assistant e credenciais MQTT nao entram em log
- logs passam por sanitizacao basica para mascarar segredos comuns

## Limitacoes da V1

- MQTT publica mensagens simples; subscribe e estado nao entram nesta etapa
- Alexa segue apenas como preparacao documental
- a UI cobre os fluxos principais, mas ainda nao possui editores especializados para playlists favoritas, entidades do Home Assistant e templates de comando

## Proximos passos sugeridos

1. adicionar media keys e volume do Windows
2. adicionar health check visual de Home Assistant e MQTT na UI
3. evoluir MQTT para subscribe e discovery
4. criar editor visual completo para comandos e perfis
5. adicionar seletor visual de entidades e cenas do Home Assistant
