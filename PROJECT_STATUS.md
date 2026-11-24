# Project Status & Roadmap — `ShanghaiSqueezeBreakout` v1.1.0

**Date:** 2026-11-24  
**Goal:** Deliver a production-ready, cTrader Cloud-compatible **XAUUSD (`M5` + `M15` + `H1`)** cBot implementing the data-discovered **`ShanghaiBox` (`00:00–02:55 UTC`) + `M15Squeeze` (`00:00–06:55` & `12:00–19:55 UTC`)** strategy with **H1 Kaufman Efficiency Ratio (`ER >= 0.22`) Chop Filter**, **Dual-Clock Zero-Breach FTMO Risk Management**, and **Account-Wide Coordination** alongside [`../SuppliesnDemandsScalping`](../SuppliesnDemandsScalping).  
**Dataset:** Read-only FTMO `XAUUSD` historical bars (`../SCALPING/data`, `2025-10-20` to `2026-11-20`, `204,034` M1 / `76,681` M5 / `25,832` M15 / `6,461` H1 bars).

---

## Verified Backtest Performance — `v1.1.0` (`H1 Kaufman ER >= 0.22` + `MaxConsecLossesPerDay = 2`)

| Preset | Window / Cost | Trades | WR% | PF | Net Profit (ROI) | 30D Step-1 (`+10%`) | 30D Step-2 (`+5%`) | Breaches (`D / O`) |
| :--- | :--- | :---: | :---: | :---: | ---: | :---: | :---: | :---: |
| **`v1.0_ftmo_balanced_075_115`** | `12M M1` (`FtmoDefault`) | 223 | 40.8% | **1.61** | **`+$118,360` (`+118.4%`)** | **`40.8%`** (`98/240`, Med `20d`) | **`65.4%`** (`157/240`) | **`0 / 0`** |
| **`v1.0_ftmo_balanced_075_115`** | `Q4_Native` (`08/23..11/21`) | 60 | 28.3% | `0.90` | `-$2,579` (`-2.6%`) | — | — | **`0 / 0`** |
| **`v1.0_ftmo_balanced_075_115`** | `12M M1` (`FtmoStress`) | 225 | 38.2% | **1.27** | `+$38,088` (`+38.1%`) | `25.4%` (`61/240`, Med `21d`) | `51.2%` (`123/240`) | **`0 / 0`** |
| **`v1.0_ftmo_fastpass_085_125`** | `12M M1` (`FtmoDefault`) | 216 | 40.3% | **1.53** | **`+$104,042` (`+104.0%`)** | **`43.8%`** (`105/240`, Med `20d`) | **`75.8%`** (`182/240`) | **`0 / 0`** |
| **`v1.0_ftmo_fastpass_085_125`** | `12M M1` (`FtmoStress`) | 225 | 37.8% | **1.32** | `+$50,821` (`+50.8%`) | `33.8%` (`81/240`, Med `19d`) | `59.2%` (`142/240`) | **`0 / 0`** |
| **`v1.0_ftmo_cons_050`** | `12M M1` (`FtmoDefault`) | 225 | 41.8% | **1.64** | `+$51,001` (`+51.0%`) | `7.1%` (`17/240`, Med `28d`) | `44.6%` (`107/240`) | **`0 / 0`** |
| **`v1.0_ftmo_cons_050`** | `OOS` / `Q4_Native` | 83 / 60 | 33.7% / 28.3% | **1.08** / `0.92` | **`+$1,810`** / `-$1,300` | — | — | **`0 / 0`** |
| **`v1.0_ftmo_cons_050`** | `12M M1` (`FtmoStress`) | 225 | 38.2% | **1.41** | `+$30,383` (`+30.4%`) | `2.1%` (`5/240`) | `32.1%` (`77/240`) | **`0 / 0`** |
| **`v1.0_ftmo_portfolio_companion_050_085`** | `12M M1` (`FtmoDefault`) | 223 | 41.3% | **1.58** | `+$76,388` (`+76.4%`) | `21.2%` (`51/240`, Med `23d`) | `50.4%` (`121/240`) | **`0 / 0`** |
| **`v1.0_ftmo_portfolio_companion_050_085`** | `OOS` / `Q4_Native` | 83 / 60 | 33.7% / 28.3% | **1.01** / `0.95` | **`+$356`** / `-$945` | — | — | **`0 / 0`** |

---

## Checklists

- [x] Implement `v1.1.0` single-file cBot (`ShanghaiSqueezeBreakout.cs`, `AccessRights.None`, `61` parameters) with `H1 Kaufman ER(14) >= 0.22` and `MaxConsecutiveLossesPerDay = 2`.
- [x] Run `dotnet build ShanghaiSqueezeBreakout.sln -c Release -p:AlgoPublish=false` (`0` warnings, `0` errors).
- [x] Run `dotnet test ShanghaiSqueezeBreakout.Tests/ShanghaiSqueezeBreakout.Tests.csproj -c Release` (**`11 / 11` passed**, `0` warnings).
- [x] Run `dotnet run --project ShanghaiSqueezeBreakout.Backtester -c Release -- evaluate --data-dir "../SCALPING/data"` (**`0 / 0` breaches** across all `4` presets, `13M`, `12M M1`, `OOS`, `Q4_Native`, and `FtmoStress`).
- [x] Run `python3 deployment/install.py` and verify `61`-parameter metadata parity + SHA-256 (`4df927d5...`, `instanceStarted: false`).
