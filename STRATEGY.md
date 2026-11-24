# Strategy Specification — `ShanghaiSqueezeBreakout` v1.0.0 (`XAUUSD` FTMO 2-Step)

## 1. Platform & Cloud Architecture
- **Robot Attribute:** `[Robot(TimeZone = TimeZones.UTC, AccessRights = AccessRights.None, DefaultSymbolName = "XAUUSD", DefaultTimeFrame = "M5")]`.
- **Cloud-Safe Guarantees:** Single-file C# implementation (`ShanghaiSqueezeBreakout/ShanghaiSqueezeBreakout.cs`) with zero network calls, zero file I/O, zero `LocalStorage`, and zero UI popups.
- **Restart & State Recovery:** Encode engine ID (`E1_BOX` / `E2_SQZ`), initial `R` risk, and trade metadata in order comments (`CultureInfo.InvariantCulture`) and restore seamlessly in `OnStart()` from `Positions` and `History`.
- **Execution Cadence:**
  - `OnBarClosed()`: Resolves strictly closed `M5` bar offset (`ResolveLastClosedBarOffset`), deduplicates by `closedBarOpenUtc`, updates `18:00–00:00 UTC` Shanghai box, `M15` compression & `H1 EMA20/50` bias, evaluates Engines 1 & 2, and manages closed-bar `M5 ATR` trailing stops and `MaxHoldM5Bars` time-stops.
  - `OnTick()`: Enforces Dual-Clock (`Europe/Prague` + `Asia/Bangkok`) daily rollover and hard equity flatten (`-2.80%`), Challenge Pass Lock (`+10.1%` / `+5.1%` with `>= 4` trading days), and real-time `Breakeven @ +1.4R`.

---

## 2. Trading Schedule & Session Blackouts (`UTC` / `UTC+7`)

| Window | Server Time (`UTC`) | Vietnam Time (`UTC+7`) | Behavior |
| :--- | :---: | :---: | :--- |
| **Engine 1: Shanghai Box Breakout** | `00:00 – 02:55` | `07:00 – 09:55` | Breaks `18:00–00:00 UTC` late-US consolidation box |
| **Engine 2: M15 Squeeze (Asia)** | `00:00 – 06:55` | `07:00 – 13:55` | `H1`-aligned `M15` compression expansion |
| **London Fakeout Blackout** | `07:00 – 11:55` | `14:00 – 18:55` | **No new breakout entries** (Discovery `PF 0.52–0.57`) |
| **Engine 2: M15 Squeeze (NY)** | `12:00 – 19:55` | `19:00 – 02:55` | `H1`-aligned `M15` compression expansion |
| **Rollover / Illiquid Blackout** | `21:00 – 23:55` | `04:00 – 06:55` | **No new entries** |
| **H1 Kaufman ER Chop Filter (`v1.1.0`)** | All Active Hours | All Active Hours | Requires `ER(14) = \|Close[t] - Close[t-14]\| / sum(\|ΔClose\|) >= 0.22` on closed `H1` bars |

---

## 3. Dual-Engine Signal Specification

### Engine 1: `ShanghaiBoxBreakout` (`00:00 – 02:55 UTC`)
1. **Consolidation Box (`18:00 – 00:00 UTC`):**
   - Measure `BoxHigh = max(High)` and `BoxLow = min(Low)` across all closed `M5` bars in `[18:00, 00:00) UTC` of the prior UTC day.
   - **Volatility Filter:** Skip the session if `BoxHigh - BoxLow > 2.2 * H1_ATR(14)` (already expanded prior to open).
2. **Entry Trigger (`M5` Closed Bar):**
   - **Long:** `Bar.Close > BoxHigh`, `PrevBar.Close <= BoxHigh`, `Bar.Close > Bar.Open`, and `|Close - Open| / max(0.01, High - Low) >= 0.50`.
   - **Short:** `Bar.Close < BoxLow`, `PrevBar.Close >= BoxLow`, `Bar.Close < Bar.Open`, and `|Close - Open| / max(0.01, High - Low) >= 0.50`.
   - **Cooldown:** `>= 24` `M5` bars (`2h`) between `ShanghaiBox` entries.
3. **Stop Loss, Target & Exit:**
   - `SL_Dist = clamp(1.4 * M15_ATR(14), $10.00, $32.00)`
   - `TP = 2.5R` (no breakeven / no trailing; `MaxHoldM5Bars = 96` (`8h`)).

### Engine 2: `M15VolatilitySqueeze` (`00:00–06:55` & `12:00–19:55 UTC`)
1. **Higher-Timeframe Trend Filter (`H1` Closed Bars):**
   - **Bullish:** `H1.Close > H1_EMA(20) && H1_EMA(20) > H1_EMA(50)`.
   - **Bearish:** `H1.Close < H1_EMA(20) && H1_EMA(20) < H1_EMA(50)`.
2. **Compression & Expansion Trigger (New Closed `M15` Bar):**
   - Compute `SqueezeHigh = max(High)` and `SqueezeLow = min(Low)` over the **6 prior closed `M15` bars** (`[m15i - 6 .. m15i - 1]`).
   - Require compression: `SqueezeHigh - SqueezeLow <= 2.2 * M15_ATR(14)`.
   - Require expansion close on `m15i`: `|Close - Open| >= 0.9 * M15_ATR(14)` and `|Close - Open| / max(0.01, High - Low) >= 0.55`.
   - **Long:** `m15i.Close > SqueezeHigh` and `H1` Bullish.
   - **Short:** `m15i.Close < SqueezeLow` and `H1` Bearish.
   - **Cooldown:** `>= 12` `M5` bars (`1h`) between `M15Squeeze` entries.
3. **Stop Loss & Fat-Tail Runner Exit:**
   - `SL_Dist = clamp(1.4 * M15_ATR(14), $10.00, $32.00)`
   - `Breakeven @ +1.4R` (`Entry ± $0.10`), `Closed-Bar ATR Trail @ +1.8R` (`Close ∓ 2.0 * M5_ATR(14)`), `TP = 4.5R`, `MaxHoldM5Bars = 192` (`16h`).

---

## 4. Dual-Clock + Account-Wide Zero-Breach FTMO Risk Wrapper

| Guardrail | Default Value | Purpose |
| :--- | :---: | :--- |
| **Dual Daily Reset Clocks** | `Europe/Prague 00:00` **AND** `Asia/Bangkok 00:00` | Prevents FTMO server midnight (`CE(S)T`) or local `UTC+7` daily breaches |
| **Daily Hard Equity Flatten** | **`-2.80%`** | Closes all bot positions & halts entries if either clock's daily DD hits `-2.80%` |
| **Daily Risk Budget Cap** | **`3.00%`** | Caps `max(DailyUsed_Prague, DailyUsed_VN) + OpenRisk + NewTradeRisk <= 3.00%` |
| **2-Tier Overall DD Throttle** | **`-2.5% -> 0.40x`**, **`-5.0% -> 0.25x`** | Eliminates `-10%` overall breaches during Q4-style drawdown months (e.g. Oct 2026) |
| **Peak-to-Trough Throttle** | **`-4.5% -> 0.50x`** | Smooths equity curve above initial balance |
| **Profit-Cushion Scaling** | `+2.0%` equity & `DayPnL >= 0` -> `1.15%` / `1.25%` | Accelerates Step-1 (`+10%`) only on earned house money; reverts immediately on dip |
| **Account-Wide Coordination** | `IncludeAllAccountPositionsInRiskGuard = true` | Includes open positions from `SuppliesnDemandsScalping` in daily risk & equity checks |
| **Challenge Pass Lock** | `Off` / `+10.1%` (`Step 1`) / `+5.1%` (`Step 2`) | Auto-flattens and halts once target is reached with `>= 4` trading days |

---

## 5. On-Chart Visuals & Live FTMO HUD
- **Boxes & Zones:** Translucent Gold (`18:00–00:00` Shanghai Box) and Cyan/Slate (`M15` 6-bar Squeeze Box) with instance-scoped object names.
- **Live HUD Panel:** Displays `UTC` & `VN` clocks, Prague & VN Daily DD (`%` vs `-2.80%` halt), Overall DD vs `-10%` floor, Active Engine status, `H1 EMA20/50` bias, Challenge Pass Lock progress, and `EnableChartVisuals` toggle (`false` for fast backtesting).
