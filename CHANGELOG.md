# Changelog

## [1.1.0] - 2026-11-24

### Added / Improved
- **H1 Kaufman Efficiency Ratio Chop Filter (`KaufmanErPeriod = 14`, `MinH1KaufmanEr = 0.22`):** Filters out two-way bear-crash whipsaw regimes where `H1` directional efficiency drops below `0.22`, lifting `12M` PF from `1.33–1.37` to **`1.53–1.64`**, `FtmoStress` PF to **`1.27–1.41`**, turning `OOS` (`2026-07-24..2026-11-20`) positive on `Cons_050` (`PF 1.08`) and `Portfolio_Companion` (`PF 1.01`), and cutting `Q4_Native` (`2026-08-23..2026-11-21`) drawdown from `-6.6%` to **`-0.9%` to `-2.6%`** (`Balanced`/`Cons`/`Companion`).
- **Daily Consecutive-Loss Guard (`MaxConsecutiveLossesPerDay = 2`):** Halts new entries for the rest of the Prague day after `2` consecutive losses.
- **Expanded Suite (`61` parameters, `11 / 11` unit tests):** Added `ComputeKaufmanEfficiencyRatio` trend-vs-chop test, updated all `4` `.cbotset` presets, and re-installed `ShanghaiSqueezeBreakout.algo` (`4df927d5...`).

## [1.0.0] - 2026-11-24

### Added
- **Single-File Production cBot (`ShanghaiSqueezeBreakout.cs`, `58` parameters):**
  - `AccessRights.None`, `TimeZones.UTC`, `DefaultSymbolName = "XAUUSD"`, `DefaultTimeFrame = "M5"`.
  - **Engine 1 (`ShanghaiBoxBreakout`, `00:00–02:55 UTC`):** Breaks the `18:00–00:00 UTC` consolidation box (`<= 2.2 * H1_ATR`) with `SL = clamp(1.4 * M15_ATR, $10, $32)` and `2.5R` target.
  - **Engine 2 (`M15VolatilitySqueeze`, `00:00–06:55` & `12:00–19:55 UTC`):** `6`-bar `M15` compression expansion aligned with `H1 EMA20/50`, `BE @ +1.4R`, `M5 ATR` trailing `@ +1.8R`, `4.5R` fat-tail target, and London `07:00–11:55 UTC` fakeout blackout.
  - **Dual-Clock + 3-Tier Survival Throttle (`0 / 0` FTMO Breaches):** Simultaneous `Europe/Prague` and `Asia/Bangkok` daily drawdown monitoring (`-2.80%` halt, `3.00%` budget cap), 3-Tier overall DD throttle (`-2% -> 0.50x`, `-4% -> 0.25x`, `-6% -> 0.12x`), and `IncludeAllAccountPositionsInRiskGuard` for safe side-by-side operation with `SuppliesnDemandsScalping`.
- **Deterministic xUnit Suite (`10 / 10` passing)** & **Calibrated `.NET 6.0` M1 Backtester** with independent 30-day FTMO Step-1/Step-2 trial runner (`v1.0_ftmo_fastpass_085_125`: **`+116.3%`** 12M ROI, **`48.3%`** 30D Step-1 pass rate, **`68.3%`** Step-2 pass rate, **`0 / 0`** breaches including `FtmoStress`).
- **`deployment/install.py` & Private GitHub Repo (`ctrader-shanghai-squeeze-breakout`).**
