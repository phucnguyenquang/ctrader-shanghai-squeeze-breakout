# Repository Guidelines

## Project Structure *(Planned & Tracked)*
- [`ShanghaiSqueezeBreakout/ShanghaiSqueezeBreakout.cs`](ShanghaiSqueezeBreakout/ShanghaiSqueezeBreakout.cs) — Single-file production cBot (`namespace cAlgo.Robots`, `AccessRights.None`, `TimeZones.UTC`, zero external HTTP/WebSocket/file/UI calls). All runtime host logic, chart visuals/HUD, and pure deterministic strategy code (`ShanghaiSqueezeStrategyCore`) must remain inside this single file for direct cTrader Cloud & Desktop deployment.
- [`ShanghaiSqueezeBreakout.Tests/`](ShanghaiSqueezeBreakout.Tests/) — Deterministic xUnit test project compiling `ShanghaiSqueezeBreakout.cs` directly (`AlgoBuild=false`, `AlgoPublish=false`).
- [`ShanghaiSqueezeBreakout.Backtester/`](ShanghaiSqueezeBreakout.Backtester/) — Standalone calibrated `.NET 6.0` (`RollForward=Major`, `AlgoBuild=false`) local CLI backtester evaluating `ShanghaiSqueezeStrategyCore` over the read-only FTMO MCP historical CSV dataset (`../SCALPING/data`, `2025-10-20` to `2026-11-20`, `H1`, `M15`, `M5`, `M1` sub-bars + `manifest.json` cost models) plus independent 30-day rolling FTMO challenge trials.
- [`presets/`](presets/) — JSON `.cbotset` configurations aligned 1:1 with compiled `.algo.metadata` property names.
- [`deployment/install.py`](deployment/install.py) — Only authorized mechanism for installing `.algo` and editable source into `~/cAlgo/Sources/Robots/` (SHA-256 verified, `instanceStarted: false`).
- [`STRATEGY.md`](STRATEGY.md) — Formal mathematical specification for `ShanghaiBoxBreakout`, `M15VolatilitySqueeze`, Dual-Clock FTMO protection, and 2-Bot Account-Wide Equity Guard.
- [`RESEARCH_BASELINE.md`](RESEARCH_BASELINE.md) — Locked 2026-11-24 empirical candle-mining baseline (`Discovery`, `Validation`, `Holdout`, `FtmoStress`, Monte Carlo, and `SuppliesnDemandsScalping v2.0.0` portfolio synergy).
- [`PROJECT_STATUS.md`](PROJECT_STATUS.md) — Phase 1–5 implementation & verification roadmap.

## Build, Test & Backtest Commands *(Available Once Phase 2–4 Are Scaffolded)*
Run from `ShanghaiSqueezeBreakout/` (always pass `-p:AlgoPublish=false` on manual cBot builds):

```sh
dotnet build ShanghaiSqueezeBreakout.sln -c Release -p:AlgoPublish=false
dotnet test ShanghaiSqueezeBreakout.Tests/ShanghaiSqueezeBreakout.Tests.csproj -c Release
dotnet run --project ShanghaiSqueezeBreakout.Backtester -c Release -- evaluate --data-dir "../SCALPING/data"
```

For an explicitly authorized installation, inspect the destination for unsynchronized edits first. Codex uses `python3 deployment/install.py --codex-no-backup` unless the user explicitly requests a backup. The manual command without the flag retains its existing backup behavior. Test installers only against isolated fixtures, never the live destination.

## Coding & Verification Standards
- Preserve `[Robot(TimeZone = TimeZones.UTC, AccessRights = AccessRights.None, DefaultSymbolName = "XAUUSD", DefaultTimeFrame = "M5")]`.
- Keep pure deterministic logic in `ShanghaiSqueezeStrategyCore` and keep all unit tests deterministic without network or workstation-clock dependencies.
- **Closed-Bar Causality:** Resolve the strictly closed primary bar offset dynamically (`ResolveLastClosedBarOffset` checking `Bars.OpenTimes.Last(0) + primaryDuration <= Server.Time` for cTrader `5.9.x` compatibility) and align higher-timeframe (`M15`, `H1`) lookups strictly by closed-bar completion timestamp (`closedBarOpenUtc + primaryDuration`). Never evaluate forming bars.
- **Backtester Parity:** Evaluate broker stop-loss fills (`TryFillBrokerStopLoss`) *before* breakeven, trailing, take-profit, or excursion/kill-switch checks in intrabar `M1` simulation.
- **Dual-Clock + Account-Wide Equity Guard:** Track daily drawdown simultaneously across `Europe/Prague` (`00:00 CE(S)T`) and `Asia/Bangkok` (`00:00 UTC+7`), and support `IncludeAllAccountPositionsInRiskGuard` so this bot can run safely alongside [`../SuppliesnDemandsScalping`](../SuppliesnDemandsScalping).
- **Chart Visuals Ownership:** Use deterministic, instance-scoped object names for the `18:00–00:00 UTC` Shanghai box, `M15` squeeze boxes, entry/SL/TP markers, and the live Dual-Clock FTMO HUD panel, with `EnableChartVisuals = false` for fast optimization.
- Require `0` compiler warnings and `0` errors across Release builds and tests.
- Never start a live or demo cTrader instance automatically during installation.
- Update [`PROJECT_STATUS.md`](PROJECT_STATUS.md), [`CHANGELOG.md`](CHANGELOG.md), and [`deployment/DEPLOYMENT.md`](deployment/DEPLOYMENT.md) whenever strategy rules, presets, or installed builds change.
