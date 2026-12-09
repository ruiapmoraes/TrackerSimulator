# TrackerSimulator

[🇧🇷 Português](#-português) | [🇺🇸 English](#-english)

---

## 🇧🇷 Português

### Sobre o Projeto

**TrackerSimulator** é uma solução em **.NET 11** que simula o tráfego de telemetria de uma frota de rastreadores GPS e exibe a movimentação em tempo real em um dashboard web com mapa interativo.

O sistema é composto por dois serviços principais desacoplados:

1. **`TrackerSimulator.Worker`**: um *Worker Service* (`BackgroundService`) que simula múltiplos rastreadores concorrentes com estado individual (posição geográfica contínua por velocidade e direção, ignição, bateria e odômetro) e envia pacotes JSON via `HTTP POST`.
2. **`TrackerSimulator.Web`**: um backend **ASP.NET Core + Blazor Web App** que recebe os pacotes em `POST /api/telemetry`, mantém o estado atual e o rastro recente em memória, retransmite as atualizações em tempo real via **SignalR** (`/hubs/telemetry`) e renderiza os dispositivos no mapa com **Leaflet + OpenStreetMap**.

### Arquitetura

```text
TrackerSimulator.Worker  ──(HTTP POST /api/telemetry)──▶  TrackerSimulator.Web
                                                                │
                                                  (SignalR /hubs/telemetry)
                                                                ▼
                                                     Dashboard Blazor + Leaflet
```

### Stack Utilizada

- **.NET 11 / C#**
- **Worker Service** (`Microsoft.Extensions.Hosting`, `BackgroundService`, `IHttpClientFactory`)
- **ASP.NET Core** (Minimal APIs, `IOptions` com validação por `DataAnnotations`)
- **Blazor Web App** (`InteractiveServer`)
- **SignalR** (atualizações em tempo real)
- **Leaflet.js + OpenStreetMap** (visualização de mapa e trajetos)
- **Serilog + OpenTelemetry** (logs estruturados, *tracing* distribuído e métricas no terminal via `ConsoleExporter`)
- **xUnit** (testes unitários)

### Estrutura da Solução

- `src/TrackerSimulator.Contracts`: contrato compartilhado (`TrackerTelemetry`, `LocationAddress`) e diagnósticos (`TelemetryDiagnostics`).
- `src/TrackerSimulator.Worker`: simulador de frota em vias reais (OSRM + fallback), geocodificação reversa opcional (Nominatim), DI dedicada (`DependencyInjection.cs`) e publicador HTTP.
- `src/TrackerSimulator.Web`: endpoints modulares (`IEndpoint` / `TelemetryEndpoints`), DI dedicada (`DependencyInjection.cs`), store em memória, Hub SignalR e dashboard Blazor com perfil de altitude e pontos clicáveis.
- `tests/TrackerSimulator.Tests`: testes unitários do simulador, roteador OSRM, geocodificador, publicador HTTP e store em memória.
- `docs/`: artigo Dev.to e planos técnicos de evolução ([road-routing-plan.md](docs/road-routing-plan.md), [observability-plan.md](docs/observability-plan.md), [route-report-geocoding-plan.md](docs/route-report-geocoding-plan.md) e [refactoring-di-endpoints-plan.md](docs/refactoring-di-endpoints-plan.md)).

### Configuração (`appsettings.json`)

As configurações do simulador ficam em `src/TrackerSimulator.Worker/appsettings.json` na seção `Simulation`:

- `DeviceCount`: quantidade de rastreadores simulados (padrão: `10`).
- `IntervalMs` / `JitterMs`: intervalo de envio e variação aleatória entre pacotes.
- `MaxConcurrentRequests`: limite de requisições HTTP simultâneas.
- `EndpointUrl`: URL de destino da API (padrão: `http://localhost:5100/api/telemetry`).
- `DryRun`: quando `true`, registra apenas nos logs sem enviar requisições HTTP.
- `BaseLatitude` / `BaseLongitude`: coordenadas iniciais da frota.
- `UseRoadRouting` / `OsrmBaseUrl` / `RouteRadiusDegrees`: roteamento em ruas reais via OSRM com fallback automático.
- `UseReverseGeocoding` / `NominatimBaseUrl`: geocodificação reversa opcional via Nominatim (desativada por padrão em tempo real para escalar para múltiplos dispositivos).

### Observabilidade & Roadmap

- **Ativo no terminal:** **Serilog** (logs estruturados) e **OpenTelemetry** (*traces* `tracker.tick` / `telemetry.ingest` e métricas `tracker.packets.generated` / `telemetry.ingested` via `ConsoleExporter`).
- **Próximos passos:** exportação OTLP para **.NET Aspire Dashboard** / Jaeger ([observability-plan.md](docs/observability-plan.md)) e geração de relatórios de rota com endereços sob demanda ([route-report-geocoding-plan.md](docs/route-report-geocoding-plan.md)).

### Como Executar

No diretório raiz do projeto, abra dois terminais:

**Terminal 1 — Backend + Dashboard Blazor:**
```powershell
dotnet run --project src/TrackerSimulator.Web
```
Acesse `http://localhost:5100` no navegador.

**Terminal 2 — Simulador de Rastreadores:**
```powershell
dotnet run --project src/TrackerSimulator.Worker
```

**Executar testes:**
```powershell
dotnet test
```

---

## 🇺🇸 English

### About the Project

**TrackerSimulator** is a **.NET 11** solution that simulates GPS tracker fleet telemetry traffic and displays live movement on an interactive web map dashboard.

The solution consists of two decoupled services:

1. **`TrackerSimulator.Worker`**: a .NET *Worker Service* (`BackgroundService`) that simulates multiple concurrent trackers with per-device state (continuous geographic movement based on speed and heading, ignition state, battery level, and odometer) and dispatches JSON packets via `HTTP POST`.
2. **`TrackerSimulator.Web`**: an **ASP.NET Core + Blazor Web App** backend that ingests packets at `POST /api/telemetry`, stores the latest state and recent trail in memory, broadcasts real-time updates over **SignalR** (`/hubs/telemetry`), and renders live markers and trails on a **Leaflet + OpenStreetMap** map.

### Architecture

```text
TrackerSimulator.Worker  ──(HTTP POST /api/telemetry)──▶  TrackerSimulator.Web
                                                                │
                                                  (SignalR /hubs/telemetry)
                                                                ▼
                                                     Blazor + Leaflet Dashboard
```

### Tech Stack

- **.NET 11 / C#**
- **Worker Service** (`Microsoft.Extensions.Hosting`, `BackgroundService`, `IHttpClientFactory`)
- **ASP.NET Core** (Minimal APIs, `IOptions` with `DataAnnotations` validation)
- **Blazor Web App** (`InteractiveServer`)
- **SignalR** (real-time telemetry broadcasting)
- **Leaflet.js + OpenStreetMap** (interactive map and device trails)
- **Serilog + OpenTelemetry** (structured logging, distributed tracing, and metrics via `ConsoleExporter`)
- **xUnit** (unit testing)

### Solution Structure

- `src/TrackerSimulator.Contracts`: shared telemetry contract (`TrackerTelemetry`, `LocationAddress`) and diagnostics (`TelemetryDiagnostics`).
- `src/TrackerSimulator.Worker`: real-road fleet simulator (OSRM + fallback), optional reverse geocoding (Nominatim), dedicated DI (`DependencyInjection.cs`), and HTTP telemetry publisher.
- `src/TrackerSimulator.Web`: modular Minimal API endpoints (`IEndpoint` / `TelemetryEndpoints`), dedicated DI (`DependencyInjection.cs`), in-memory store, SignalR Hub, and Blazor dashboard with altitude profile and clickable trail points.
- `tests/TrackerSimulator.Tests`: unit tests for the simulator, OSRM route provider, reverse geocoder, HTTP publisher, and telemetry store.
- `docs/`: Dev.to article draft and technical evolution plans ([road-routing-plan.md](docs/road-routing-plan.md), [observability-plan.md](docs/observability-plan.md), [route-report-geocoding-plan.md](docs/route-report-geocoding-plan.md), and [refactoring-di-endpoints-plan.md](docs/refactoring-di-endpoints-plan.md)).

### Configuration (`appsettings.json`)

Simulation settings are located in `src/TrackerSimulator.Worker/appsettings.json` under `Simulation`:

- `DeviceCount`: number of simulated trackers (default: `10`).
- `IntervalMs` / `JitterMs`: dispatch interval and random per-tick jitter.
- `MaxConcurrentRequests`: maximum concurrent HTTP requests.
- `EndpointUrl`: target API endpoint (default: `http://localhost:5100/api/telemetry`).
- `DryRun`: when `true`, logs telemetry payloads without making HTTP requests.
- `BaseLatitude` / `BaseLongitude`: initial fleet coordinates.
- `UseRoadRouting` / `OsrmBaseUrl` / `RouteRadiusDegrees`: real-street routing via OSRM with automatic offline fallback.
- `UseReverseGeocoding` / `NominatimBaseUrl`: optional reverse geocoding via Nominatim (disabled by default in real-time streaming to scale across devices).

### Observability & Roadmap

- **Active in terminal:** **Serilog** (structured logs) and **OpenTelemetry** (`tracker.tick` / `telemetry.ingest` traces and `tracker.packets.generated` / `telemetry.ingested` metrics via `ConsoleExporter`).
- **Next steps:** OTLP export to **.NET Aspire Dashboard** / Jaeger ([observability-plan.md](docs/observability-plan.md)) and on-demand route reports with addresses ([route-report-geocoding-plan.md](docs/route-report-geocoding-plan.md)).

### How to Run

From the repository root, open two terminals:

**Terminal 1 — Backend + Blazor Dashboard:**
```powershell
dotnet run --project src/TrackerSimulator.Web
```
Open `http://localhost:5100` in your browser.

**Terminal 2 — Tracker Simulator:**
```powershell
dotnet run --project src/TrackerSimulator.Worker
```

**Run tests:**
```powershell
dotnet test
```

---

## Autor / Author

**Rui De Moraes**  
GitHub: [@ruiapmoraes](https://github.com/ruiapmoraes)
