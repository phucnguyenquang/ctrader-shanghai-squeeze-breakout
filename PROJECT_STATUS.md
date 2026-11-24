# Project Status & Roadmap — `ShanghaiSqueezeBreakout` v1.0.0

**Date:** 2026-11-24  
**Goal:** Deliver a production-ready, cTrader Cloud-compatible **XAUUSD (`M5` + `M15` + `H1`)** cBot implementing the data-discovered **`ShanghaiBox` (`00:00–02:55 UTC`) + `M15Squeeze` (`00:00–06:55` & `12:00–19:55 UTC`)** strategy with **Dual-Clock Zero-Breach FTMO Risk Management** and **Account-Wide Coordination** alongside [`../SuppliesnDemandsScalping`](../SuppliesnDemandsScalping).  
**Dataset:** Read-only FTMO `XAUUSD` historical bars (`../SCALPING/data`, `2025-10-20` to `2026-11-20`, `204,034` M1 / `76,681` M5 / `25,832` M15 / `6,461` H1 bars).

---

## Phase Roadmap

| Phase | Scope | Status | Verification |
| :--- | :--- | :---: | :--- |
| **Phase 1: Inverse Candle Discovery & Spec** | Mine `204k` M1 bars across locked Discovery/Validation/Holdout splits; formalize `ShanghaiBox + M15Squeeze` & Dual-Clock Risk Wrapper | **Complete** | Logged in [`RESEARCH_BASELINE.md`](RESEARCH_BASELINE.md) & [`STRATEGY.md`](STRATEGY.md) |
| **Phase 2: Single-File cBot (`v1.0.0`)** | Implement [`ShanghaiSqueezeBreakout.cs`](ShanghaiSqueezeBreakout/ShanghaiSqueezeBreakout.cs) (`AccessRights.None`, `TimeZones.UTC`, `58` parameters) | **Complete** | `dotnet build -c Release -p:AlgoPublish=false` (`0` warnings, `0` errors, `72,392` bytes) |
| **Phase 3: Deterministic xUnit Suite** | Implement [`ShanghaiSqueezeBreakout.Tests/`](ShanghaiSqueezeBreakout.Tests/) (DST Prague/VN clocks, causality, Shanghai box, M15 squeeze, 3-Tier DD throttle, SL-first parity, preset parity) | **Complete** | **`10 / 10` passed** (`0` warnings, `0` errors) |
| **Phase 4: Calibrated M1 Backtester & Presets** | Implement [`ShanghaiSqueezeBreakout.Backtester/`](ShanghaiSqueezeBreakout.Backtester/) + `4` `.cbotset` presets with 3-Tier Survival Throttle | **Complete** | **`0 / 0` FTMO breaches across all `264/240` rolling 30D windows** across all `4` presets & `FtmoStress` |
| **Phase 5: Deployment & Private Git Repo** | `deployment/install.py` SHA-256 verified install to `~/cAlgo/Sources/Robots/` + private GitHub repo (`ctrader-shanghai-squeeze-breakout`) | **Complete** | Installed (`49265add...`, `instanceStarted: false`, `58` params validated) |

---

## Verified Backtest Performance — `v1.0.0` (With 3-Tier Survival Throttle)

| Preset | Window / Cost | Trades | WR% | PF | Net Profit (ROI) | 30D Step-1 (`+10%`) | 30D Step-2 (`+5%`) | Breaches (`D / O`) |
| :--- | :--- | :---: | :---: | :---: | ---: | :---: | :---: | :---: |
| **`v1.0_ftmo_fastpass_085_125`** | `12M M1` (`FtmoDefault`) | 389 | 38.0% | **1.35** | **`+$116,283` (`+116.3%`)** | **`48.3%`** (`116/240`, Med `14d`) | **`68.3%`** (`164/240`) | **`0 / 0`** |
| **`v1.0_ftmo_fastpass_085_125`** | `12M M1` (`FtmoStress`) | 410 | 35.4% | **1.18** | `+$47,966` (`+48.0%`) | `36.2%` (`87/240`, Med `14d`) | `56.2%` (`135/240`) | **`0 / 0`** |
| **`v1.0_ftmo_balanced_075_115`** | `12M M1` (`FtmoDefault`) | 405 | 37.8% | **1.35** | **`+$105,762` (`+105.8%`)** | **`43.8%`** (`105/240`, Med `14d`) | **`63.3%`** (`152/240`) | **`0 / 0`** |
| **`v1.0_ftmo_balanced_075_115`** | `12M M1` (`FtmoStress`) | 415 | 35.9% | **1.13** | `+$28,850` (`+28.8%`) | `32.1%` (`77/240`, Med `14d`) | `50.8%` (`122/240`) | **`0 / 0`** |
| **`v1.0_ftmo_cons_050`** | `12M M1` (`FtmoDefault`) | 418 | 38.5% | **1.33** | `+$49,311` (`+49.3%`) | `23.3%` (`56/240`, Med `23d`) | `51.2%` (`123/240`) | **`0 / 0`** |
| **`v1.0_ftmo_cons_050`** | `12M M1` (`FtmoStress`) | 419 | 36.0% | **1.18** | `+$24,569` (`+24.6%`) | `15.0%` (`36/240`, Med `24d`) | `44.6%` (`107/240`) | **`0 / 0`** |
| **`v1.0_ftmo_portfolio_companion_050_085`** | `12M M1` (`FtmoDefault`) | 407 | 37.6% | **1.37** | `+$77,358` (`+77.4%`) | `32.5%` (`78/240`, Med `19d`) | `53.8%` (`129/240`) | **`0 / 0`** |

---

## Checklists

- [x] Implement `v1.0.0` single-file cBot (`ShanghaiSqueezeBreakout.cs`, `AccessRights.None`, `58` parameters).
- [x] Run `dotnet build ShanghaiSqueezeBreakout.sln -c Release -p:AlgoPublish=false` (`0` warnings, `0` errors).
- [x] Run `dotnet test ShanghaiSqueezeBreakout.Tests/ShanghaiSqueezeBreakout.Tests.csproj -c Release` (**`10 / 10` passed**, `0` warnings).
- [x] Run `dotnet run --project ShanghaiSqueezeBreakout.Backtester -c Release -- evaluate --data-dir "../SCALPING/data"` (**`0 / 0` breaches** across all `4` presets, `13M`, `12M M1`, and `FtmoStress`).
- [x] Run `python3 deployment/install.py` and verify `58`-parameter metadata parity + SHA-256 (`49265add...`, `instanceStarted: false`).
