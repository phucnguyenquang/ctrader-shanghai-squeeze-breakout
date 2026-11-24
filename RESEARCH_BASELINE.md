# Research Baseline — 2026-11-24 Inverse Candle Discovery (`XAUUSD`)

This document locks the empirical quantitative findings from the 2026-11-24 Inverse Historical Candle Discovery study over `../SCALPING/data` (`2025-10-20` to `2026-11-20`, `204,034` M1 bars) so all Phase 2–4 engineering decisions remain anchored to verified out-of-sample data.

---

## 1. Chronological Splits & FTMO Cost Models
- **Discovery (Train):** `2025-11-21` .. `2026-06-10` (~6.6 months)
- **Validation (Prune / Select):** `2026-06-10` .. `2026-09-01` (~2.7 months)
- **Untouched Holdout (Final OOS):** `2026-09-01` .. `2026-11-20` (~2.7 months)
- **`FtmoDefault`:** `$0.43` spread, `$0.00` slippage, `$30/M/side` commission (`$0.71/oz` round-turn friction at `$4,631.78` median price).
- **`FtmoStress`:** `$0.65` spread, `$0.25/fill` adverse slippage, `$30/M/side` commission (`$1.43/oz` round-turn friction).

---

## 2. Empirical Microstructure Findings
1. **Stop-Loss Scale Rule:** `M5 ATR(14)` median is `$5.41` (`p75 = $7.60`), while NY `M5` bars average `$9.37–$10.38` range. Tight `$5–$7` M5 stops lose `14%–29%` of `1R` to friction and get wicked out by noise. `M15 ATR(14)`-scaled stops (`$10–$32`) cut `FtmoStress` friction to `4%–10%` of `1R`.
2. **London (`07:00–11:55 UTC`) Breakout Blackout:** Naive breakouts during `07:00–11:55 UTC` failed on Discovery (`PF 0.52–0.57`), and fading London sweeps broke even (`PF 1.04`).
3. **Discarded Hypotheses:**
   - `A2_PDHL_Sweep_RR2.0` (`PF 0.51`, `-76.1R`), `Lon_AsiaRangeBO` (`PF 0.52`, `-49.2R`), `F1_M15FVG_H1` tight M5 SL (`PF 0.71`, `-50.1R`), `C1_TrendPB` tight M5 SL (`PF 0.82`, `-68.4R`), `A4_M15Donch16_Fade` (`PF 0.87`, `-66.8R`).
   - Pruned at **Validation Gate (`< 1.15 PF`)**: `E2_TrendDonch` (`Validation PF 0.90`) and `UsPullback` (`Validation PF 1.02`).

---

## 3. Surviving 2-Engine Baseline (`ShanghaiBox + M15Squeeze`, `Bal_075_115`)

| Split / Regime | Trades | WR% | PF | Net ROI | Net R | Max PTT DD% | Worst Daily DD% | 30D Step-1 Pass | Breaches (`D/O`) |
| :--- | :---: | :---: | :---: | ---: | ---: | :---: | :---: | :---: | :---: |
| **Discovery** (`2025-11-21..2026-06-10`) | 221 | 42.5% | **1.62** | `+92.8%` | `+81.8R` | 7.61% | 2.88% | `72/122` (`59.0%`) | `0 / 0` |
| **Validation** (`2026-06-10..2026-09-01`) | 91 | 40.7% | **1.22** | `+10.7%` | `+21.8R` | 7.33% | 3.00% | `15/38` (`39.5%`) | `0 / 0` |
| **Holdout** (`2026-09-01..2026-11-20`) | 104 | 27.9% | **0.86** | `-5.3%` | `-14.6R` | 13.66% | 2.99% | `9/37` (`24.3%`) | `0 / 5` |
| **Full 12M M1** (`FtmoDefault`) | 406 | 38.7% | **1.36** | **`+121.4%`** | `+105.6R` | 12.59% | 3.01% | `100/239` (`41.8%`) | `0 / 5` |
| **Full 12M M1** (`FtmoStress`) | 416 | 35.6% | **1.16** | `+34.8%` | `+49.9R` | 17.13% | 3.01% | `79/239` (`33.1%`) | `0 / 8` |

- **Engine Attribution (`Full 12M`):**
  - `P2_ShanghaiBox`: `199` trades, `42.2% WR`, `PF 1.40`, `+$72,158` (`+62.9R`)
  - `P2_M15Squeeze`: `207` trades, `35.3% WR`, `PF 1.32`, `+$49,266` (`+43.0R`)
- **Quarterly Stability:** `Q1: +69.2% (PF 2.37)`, `Q2: +9.4% (PF 1.24)`, `Q3: +10.7% (PF 1.21)`, `Q4: -8.9% (PF 0.79)`.
- **Monthly Net R:** `2025-11: +2.2R`, `12: +13.6R`, `2026-01: +22.8R`, `02: +18.4R`, `03: +5.1R`, `04: +2.8R`, `05: +19.4R`, `06: +7.6R`, `07: +17.0R`, `08: +1.2R`, `09: +9.8R`, `10: -13.5R`, `11: -0.6R`.
- **1,000-Run Daily-Block Monte Carlo (`21` active days):** `477 / 1,000 (47.7%)` Step-1 Pass Rate, `0 / 1,000` breaches, End ROI `p10=-3.9%`, `p25=-0.7%`, `p50=+8.4%`, `p75=+11.6%`, `p90=+13.8%`.

---

## 4. Portfolio Synergy with `SuppliesnDemandsScalping v2.0.0`
- `SuppliesnDemandsScalping v2.0.0` (`03:00–10:00 UTC` S&D pullbacks) earned **`+$7,409` (`+5.25R`) across Aug–Nov 2026** (`Aug +$3,763`, `Sep +$2,627`, `Oct +$797`, `Nov +$3,846` — offsetting `July -$1,570` / `Aug–Nov` net `+$7,409`), directly hedging `ShanghaiSqueezeBreakout`'s October `-13.5R` breakout drawdown.
- **Phase 4 Engineering Goal:** Upgrade the overall drawdown throttle from single-step (`-3.0% -> 0.50x`) to **2-Tier (`-2.5% -> 0.40x`, `-5.0% -> 0.25x`)** so even `0.75%->1.15%` and `0.85%->1.25%` achieve `0 / 263` FTMO breaches across all windows including October 2026.
