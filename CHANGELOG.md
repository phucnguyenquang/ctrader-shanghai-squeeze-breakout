# Changelog

## [1.0.0] - 2026-11-24

### Added
- **Single-File Production cBot (`ShanghaiSqueezeBreakout.cs`, `58` parameters):**
  - `AccessRights.None`, `TimeZones.UTC`, `DefaultSymbolName = "XAUUSD"`, `DefaultTimeFrame = "M5"`.
  - **Engine 1 (`ShanghaiBoxBreakout`, `00:00–02:55 UTC`):** Breaks the `18:00–00:00 UTC` consolidation box (`<= 2.2 * H1_ATR`) with `SL = clamp(1.4 * M15_ATR, $10, $32)` and `2.5R` target.
  - **Engine 2 (`M15VolatilitySqueeze`, `00:00–06:55` & `12:00–19:55 UTC`):** `6`-bar `M15` compression expansion aligned with `H1 EMA20/50`, `BE @ +1.4R`, `M5 ATR` trailing `@ +1.8R`, `4.5R` fat-tail target, and London `07:00–11:55 UTC` fakeout blackout.
  - **Dual-Clock + 3-Tier Survival Throttle (`0 / 0` FTMO Breaches):** Simultaneous `Europe/Prague` and `Asia/Bangkok` daily drawdown monitoring (`-2.80%` halt, `3.00%` budget cap), 3-Tier overall DD throttle (`-2% -> 0.50x`, `-4% -> 0.25x`, `-6% -> 0.12x`), and `IncludeAllAccountPositionsInRiskGuard` for safe side-by-side operation with `SuppliesnDemandsScalping`.
- **Deterministic xUnit Suite (`10 / 10` passing)** & **Calibrated `.NET 6.0` M1 Backtester** with independent 30-day FTMO Step-1/Step-2 trial runner (`v1.0_ftmo_fastpass_085_125`: **`+116.3%`** 12M ROI, **`48.3%`** 30D Step-1 pass rate, **`68.3%`** Step-2 pass rate, **`0 / 0`** breaches including `FtmoStress`).
- **`deployment/install.py` & Private GitHub Repo (`ctrader-shanghai-squeeze-breakout`).**
