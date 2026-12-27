# `ShanghaiSqueezeBreakout` — FTMO 2-Step `XAUUSD` Breakout & Squeeze cBot (`v1.0.0` Planned)

Standalone single-file **cTrader Automate** cBot (`AccessRights.None`, `TimeZones.UTC`) engineered from the **2026-11-24 Inverse Candle Discovery Study** ([`RESEARCH_BASELINE.md`](RESEARCH_BASELINE.md)) to solve the **FTMO 30-Day Step-1 (`+10%`)** trade-frequency bottleneck while maintaining institutional zero-breach drawdown discipline.

Designed to run either **standalone** or **side-by-side** with [`../SuppliesnDemandsScalping`](../SuppliesnDemandsScalping) (`v2.0.0`) on the same FTMO account via a shared **Account-Wide Dual-Clock Equity Guard**.

---

## Architecture Overview

```mermaid
flowchart TD
    M5["Closed M5 / M15 / H1 Bars (Strict Causality)"] --> Clock{"UTC Session & Dual-Clock Guard"}
    Clock -->|"21:00 - 23:55 UTC"| Flat["Rollover Blackout (No Entries)"]
    Clock -->|"07:00 - 11:55 UTC"| Lon["London Fakeout Blackout (PF 0.52-0.57)"]
    Clock -->|"00:00 - 02:55 UTC"| E1["Engine 1: Shanghai Box Breakout"]
    Clock -->|"00:00 - 06:55 & 12:00 - 19:55 UTC"| E2["Engine 2: M15 Volatility Squeeze Expansion"]

    E1 -->|"Break 18:00-00:00 Box <= 2.2*H1_ATR, SL=1.4*M15_ATR, TP=2.5R"| Risk["Dual-Clock + 2-Tier DD Risk Wrapper"]
    E2 -->|"6-bar M15 Range <= 2.2*M15_ATR + H1 EMA20/50 Aligned, BE@1.4R, Trail@1.8R, TP=4.5R"| Risk

    Risk -->|"Prague & VN Daily DD < 2.8% | Budget Cap <= 3.0% | 2-Tier Overall DD Throttle"| Exec["cTrader Cloud / Desktop Execution"]
```

---

## Planned `.cbotset` Preset Matrix

| Preset | Risk Model | Target Role | Research Baseline (`12M` M1) |
| :--- | :---: | :--- | :--- |
| `presets/v1.0_ftmo_cons_050.cbotset` | `0.50%` flat + 2-Tier DD Throttle | **Funded / Step-2 (`0/0` Breaches)** | `418` trades, `PF 1.29` (`Stress 1.17`), `+44.1%` ROI, `54.0%` 30D Step-2, **`0 / 263` breaches** |
| `presets/v1.0_ftmo_balanced_075_115.cbotset` | `0.75% -> 1.15%` Cushion + 2-Tier DD Throttle | **Step-1 Balanced (`+10%`)** | `406` trades, `PF 1.36` (`Stress 1.16`), **`+121.4%` ROI**, `41.8%` 30D Step-1 (`47.7%` MC), `64.9%` Step-2 |
| `presets/v1.0_ftmo_fastpass_085_125.cbotset` | `0.85% -> 1.25%` Cushion + 2-Tier DD Throttle | **Step-1 Fast-Pass (`+10%`)** | `409` trades, `PF 1.30` (`Stress 1.16`), `+99.0%` ROI, **`46.0%` 30D Step-1**, `66.9%` Step-2 |

---

## 2-Bot FTMO Portfolio Playbook (Pairing with `SuppliesnDemandsScalping v2.0.0`)

| Bot | Active UTC Hours | Setup Type | 12–13M Role |
| :--- | :---: | :--- | :--- |
| [`SuppliesnDemandsScalping v2.0.0`](../SuppliesnDemandsScalping) | `03:00–10:00 UTC` | `M15` S&D + Breaker Pullbacks (`5.0R` runner) | High-PF (`1.99`) Q4 hedge (`+$7,409` across Aug–Nov 2026) |
| **`ShanghaiSqueezeBreakout v1.0.0`** | `00:00–06:55` & `12:00–19:55 UTC` | `18:00–00:00` Box BO + `M15` Squeeze Expansion | High-cadence (`34/mo`) engine (`41.8%–47.7%` 30D Step-1 pass) |

> **Combined Account Safety:** Enable `IncludeAllAccountPositionsInRiskGuard = true` in `ShanghaiSqueezeBreakout` so both cBots share one unified `< 2.8%` daily loss limit and `<= 3.0%` daily risk budget on the same FTMO account.

---

## Project Documents

- [`PROJECT_STATUS.md`](PROJECT_STATUS.md) — Phase 1–5 roadmap, implementation checklists, and acceptance gates.
- [`STRATEGY.md`](STRATEGY.md) — Complete mathematical specification, risk guardrails, and HUD design.
- [`RESEARCH_BASELINE.md`](RESEARCH_BASELINE.md) — Full 2026-11-24 inverse candle-mining & out-of-sample report.
- [`AGENTS.md`](AGENTS.md) — Engineering, causality, and verification rules.
- [`CHANGELOG.md`](CHANGELOG.md) — Versioned history.
- [`deployment/DEPLOYMENT.md`](deployment/DEPLOYMENT.md) — Installation & SHA-256 verification log.

---

## Build, Test & Backtest Commands *(Available Once Phase 2–4 Are Scaffolded)*

```sh
dotnet build ShanghaiSqueezeBreakout.sln -c Release -p:AlgoPublish=false
dotnet test ShanghaiSqueezeBreakout.Tests/ShanghaiSqueezeBreakout.Tests.csproj -c Release
dotnet run --project ShanghaiSqueezeBreakout.Backtester -c Release -- evaluate --data-dir "../SCALPING/data"
```

For an explicitly authorized installation, inspect the destination for unsynchronized edits first. Codex uses `python3 deployment/install.py --codex-no-backup` unless the user explicitly requests a backup. The manual command without the flag retains its existing backup behavior. Test installers only against isolated fixtures, never the live destination.
