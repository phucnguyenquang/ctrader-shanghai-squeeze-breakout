using System;
using System.Collections.Generic;
using System.Globalization;
using cAlgo.API;
using cAlgo.API.Indicators;

namespace cAlgo.Robots
{
    #region Enums & Strategy Data Contracts

    public enum EngineKind
    {
        None = 0,
        ShanghaiBox = 1,
        M15Squeeze = 2
    }

    public struct BarSnapshot
    {
        public DateTime OpenTimeUtc { get; set; }
        public double Open { get; set; }
        public double High { get; set; }
        public double Low { get; set; }
        public double Close { get; set; }
        public double TickVolume { get; set; }

        public double Range => High - Low;
        public double Body => Math.Abs(Close - Open);
        public bool IsBullish => Close > Open;
        public bool IsBearish => Close < Open;
    }

    public sealed class ShanghaiSqueezeParams
    {
        // 1. Session & Blackouts (UTC)
        public bool EnableShanghaiBoxEngine { get; set; } = true;
        public int ShanghaiBoxStartHourUtc { get; set; } = 18;
        public int ShanghaiBoxBreakoutEndHourUtc { get; set; } = 3;
        public bool EnableM15SqueezeEngine { get; set; } = true;
        public int LondonBlackoutStartHourUtc { get; set; } = 7;
        public int LondonBlackoutEndHourUtc { get; set; } = 12;
        public int RolloverBlackoutStartHourUtc { get; set; } = 21;
        public int KaufmanErPeriod { get; set; } = 14;
        public double MinH1KaufmanEr { get; set; } = 0.22;

        // 2. Engine 1: Shanghai Box Breakout
        public double MaxShanghaiBoxH1Atr { get; set; } = 2.2;
        public double ShanghaiBreakoutMinBodyRatio { get; set; } = 0.50;
        public double ShanghaiSlM15AtrMult { get; set; } = 1.4;
        public double ShanghaiTargetRR { get; set; } = 2.5;
        public int ShanghaiMaxHoldM5Bars { get; set; } = 96;
        public int ShanghaiCooldownM5Bars { get; set; } = 24;

        // 3. Engine 2: M15 Volatility Squeeze
        public int H1FastEmaPeriod { get; set; } = 20;
        public int H1SlowEmaPeriod { get; set; } = 50;
        public int SqueezeLookbackBarsM15 { get; set; } = 6;
        public double MaxSqueezeRangeM15Atr { get; set; } = 2.2;
        public double MinSqueezeExpansionBodyM15Atr { get; set; } = 0.90;
        public double MinSqueezeExpansionBodyRatio { get; set; } = 0.55;
        public double SqueezeSlM15AtrMult { get; set; } = 1.4;
        public double SqueezeTargetRR { get; set; } = 4.5;
        public double SqueezeBreakevenTriggerRR { get; set; } = 1.4;
        public int BreakevenBufferTicks { get; set; } = 10;
        public double SqueezeTrailingTriggerRR { get; set; } = 1.8;
        public double SqueezeTrailingM5AtrMult { get; set; } = 2.0;
        public int SqueezeMaxHoldM5Bars { get; set; } = 192;
        public int SqueezeCooldownM5Bars { get; set; } = 12;

        // 4. Sizing & Pre-Entry Guards
        public int AtrPeriod { get; set; } = 14;
        public double MinSlPrice { get; set; } = 10.0;
        public double MaxSlPrice { get; set; } = 32.0;
        public double MaxSpreadAtr { get; set; } = 0.35;
        public double MaxAbsoluteSpreadPrice { get; set; } = 1.20;
        public double RiskPercent { get; set; } = 0.75;
        public bool EnableProfitCushionScaling { get; set; } = true;
        public double StartingAccountBalance { get; set; } = 100000.0;
        public double ProfitCushionThresholdPercent { get; set; } = 2.0;
        public double CushionRiskPercent { get; set; } = 1.15;
        public int MaxConcurrentPositions { get; set; } = 2;
        public int MaxTradesPerDay { get; set; } = 6;
        public int MaxConsecutiveLossesPerDay { get; set; } = 2;
        public int MinBarsBetweenTrades { get; set; } = 2;

        // 5. Dual-Clock & 3-Tier Zero-Breach FTMO Guardrails
        public double DailyHardLossLimitPercent { get; set; } = 2.80;
        public double DailyBudgetCapPercent { get; set; } = 3.00;
        public double DailyProfitLockPercent { get; set; } = 0.0;
        public bool IncludeAllAccountPositionsInRiskGuard { get; set; } = true;
        public bool EnableSurvivalDrawdownThrottle { get; set; } = true;
        public double OverallDdTier1Percent { get; set; } = 2.0;
        public double OverallDdTier1Factor { get; set; } = 0.50;
        public double OverallDdTier2Percent { get; set; } = 4.0;
        public double OverallDdTier2Factor { get; set; } = 0.25;
        public double OverallDdTier3Percent { get; set; } = 6.0;
        public double OverallDdTier3Factor { get; set; } = 0.12;
        public double PeakDdThrottlePercent { get; set; } = 4.5;
        public double PeakDdThrottleFactor { get; set; } = 0.50;
        public double ChallengeTargetLockPercent { get; set; } = 0.0;
        public int MinTradingDaysForTargetLock { get; set; } = 4;
        public string BotLabel { get; set; } = "SSQ_XAU_FTMO";

        // 6. Visuals & HUD
        public bool EnableChartVisuals { get; set; } = true;
        public bool ShowHudAtTopRight { get; set; } = true;

        public ShanghaiSqueezeParams Clone() => (ShanghaiSqueezeParams)MemberwiseClone();
    }

    public sealed class StrategySignal
    {
        public EngineKind Engine { get; set; }
        public TradeType Direction { get; set; }
        public double RawStopLossPrice { get; set; }
        public double TargetRR { get; set; }
        public double BreakevenTriggerRR { get; set; }
        public double TrailingTriggerRR { get; set; }
        public double TrailingM5AtrMult { get; set; }
        public int MaxHoldM5Bars { get; set; }
        public string Reason { get; set; }
    }

    public sealed class OrderSizingResult
    {
        public bool IsValid { get; set; }
        public double VolumeInUnits { get; set; }
        public double StopLossPrice { get; set; }
        public double TakeProfitPrice { get; set; }
        public double SlDistancePrice { get; set; }
        public double SlPips { get; set; }
        public double TpPips { get; set; }
        public double EffectiveRiskPercent { get; set; }
        public string Comment { get; set; }
        public string RejectionReason { get; set; }
    }

    public sealed class DualClockProtectionState
    {
        public bool IsPragueLossHalted { get; set; }
        public bool IsVnLossHalted { get; set; }
        public bool IsDailyProfitLocked { get; set; }
        public bool IsChallengeTargetLocked { get; set; }
        public double PragueDailyDdPercent { get; set; }
        public double VnDailyDdPercent { get; set; }
        public double PragueDailyPnlDollars { get; set; }
        public bool IsAnyHalted => IsPragueLossHalted || IsVnLossHalted || IsDailyProfitLocked || IsChallengeTargetLocked;
    }

    public sealed class TrackedPositionState
    {
        public int PositionId { get; set; }
        public EngineKind Engine { get; set; }
        public DateTime EntryUtc { get; set; }
        public double InitialRiskPrice { get; set; }
        public double BreakevenTriggerRR { get; set; }
        public double TrailingTriggerRR { get; set; }
        public double TrailingM5AtrMult { get; set; }
        public int MaxHoldM5Bars { get; set; }
        public bool BreakevenMoved { get; set; }
        public double MaxFavorableR { get; set; }
        public DateTime LastModifyAttemptUtc { get; set; }
        public DateTime LastCloseAttemptUtc { get; set; }
    }

    #endregion

    /// <summary>
    /// Single-file cTrader Cloud-compatible XAUUSD Shanghai Box + M15 Volatility Squeeze cBot.
    /// AccessRights.None, UTC-aligned, Dual-Clock FTMO protection, and Account-Wide risk coordination.
    /// </summary>
    [Robot(TimeZone = TimeZones.UTC, AccessRights = AccessRights.None, DefaultSymbolName = "XAUUSD", DefaultTimeFrame = "M5")]
    public class ShanghaiSqueezeBreakout : Robot
    {
        private static readonly TimeSpan ActionRetryCooldown = TimeSpan.FromSeconds(5);

        #region Parameters — 1. Session & Blackouts (UTC)

        [Parameter("Enable Shanghai Box Engine", DefaultValue = true, Group = "1. Session & Blackouts (UTC)")]
        public bool EnableShanghaiBoxEngine { get; set; }

        [Parameter("Shanghai Box Start Hour (UTC)", DefaultValue = 18, MinValue = 12, MaxValue = 23, Step = 1, Group = "1. Session & Blackouts (UTC)")]
        public int ShanghaiBoxStartHourUtc { get; set; }

        [Parameter("Shanghai Breakout End Hour (UTC)", DefaultValue = 3, MinValue = 1, MaxValue = 6, Step = 1, Group = "1. Session & Blackouts (UTC)")]
        public int ShanghaiBoxBreakoutEndHourUtc { get; set; }

        [Parameter("Enable M15 Squeeze Engine", DefaultValue = true, Group = "1. Session & Blackouts (UTC)")]
        public bool EnableM15SqueezeEngine { get; set; }

        [Parameter("London Blackout Start (UTC)", DefaultValue = 7, MinValue = 5, MaxValue = 10, Step = 1, Group = "1. Session & Blackouts (UTC)")]
        public int LondonBlackoutStartHourUtc { get; set; }

        [Parameter("London Blackout End (UTC)", DefaultValue = 12, MinValue = 9, MaxValue = 14, Step = 1, Group = "1. Session & Blackouts (UTC)")]
        public int LondonBlackoutEndHourUtc { get; set; }

        [Parameter("Rollover Blackout Start (UTC)", DefaultValue = 21, MinValue = 19, MaxValue = 23, Step = 1, Group = "1. Session & Blackouts (UTC)")]
        public int RolloverBlackoutStartHourUtc { get; set; }

        [Parameter("H1 Kaufman ER Period", DefaultValue = 14, MinValue = 5, MaxValue = 48, Step = 1, Group = "1. Session & Blackouts (UTC)")]
        public int KaufmanErPeriod { get; set; }

        [Parameter("Min H1 Kaufman ER (0=Off)", DefaultValue = 0.22, MinValue = 0.0, MaxValue = 0.70, Step = 0.02, Group = "1. Session & Blackouts (UTC)")]
        public double MinH1KaufmanEr { get; set; }

        #endregion

        #region Parameters — 2. Engine 1: Shanghai Box Breakout

        [Parameter("Max Box Height (H1 ATR)", DefaultValue = 2.2, MinValue = 0.5, MaxValue = 5.0, Step = 0.1, Group = "2. Engine 1: Shanghai Box Breakout")]
        public double MaxShanghaiBoxH1Atr { get; set; }

        [Parameter("Breakout Min Body Ratio", DefaultValue = 0.50, MinValue = 0.20, MaxValue = 0.90, Step = 0.05, Group = "2. Engine 1: Shanghai Box Breakout")]
        public double ShanghaiBreakoutMinBodyRatio { get; set; }

        [Parameter("SL Multiplier (M15 ATR)", DefaultValue = 1.4, MinValue = 0.5, MaxValue = 3.0, Step = 0.1, Group = "2. Engine 1: Shanghai Box Breakout")]
        public double ShanghaiSlM15AtrMult { get; set; }

        [Parameter("Target RR", DefaultValue = 2.5, MinValue = 1.0, MaxValue = 6.0, Step = 0.1, Group = "2. Engine 1: Shanghai Box Breakout")]
        public double ShanghaiTargetRR { get; set; }

        [Parameter("Max Hold (M5 Bars)", DefaultValue = 96, MinValue = 12, MaxValue = 288, Step = 12, Group = "2. Engine 1: Shanghai Box Breakout")]
        public int ShanghaiMaxHoldM5Bars { get; set; }

        [Parameter("Cooldown (M5 Bars)", DefaultValue = 24, MinValue = 1, MaxValue = 72, Step = 1, Group = "2. Engine 1: Shanghai Box Breakout")]
        public int ShanghaiCooldownM5Bars { get; set; }

        #endregion

        #region Parameters — 3. Engine 2: M15 Volatility Squeeze

        [Parameter("H1 Fast EMA Period", DefaultValue = 20, MinValue = 5, MaxValue = 100, Step = 5, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public int H1FastEmaPeriod { get; set; }

        [Parameter("H1 Slow EMA Period", DefaultValue = 50, MinValue = 10, MaxValue = 200, Step = 5, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public int H1SlowEmaPeriod { get; set; }

        [Parameter("Squeeze Lookback (M15 Bars)", DefaultValue = 6, MinValue = 3, MaxValue = 16, Step = 1, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public int SqueezeLookbackBarsM15 { get; set; }

        [Parameter("Max Squeeze Range (M15 ATR)", DefaultValue = 2.2, MinValue = 0.8, MaxValue = 4.0, Step = 0.1, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public double MaxSqueezeRangeM15Atr { get; set; }

        [Parameter("Min Expansion Body (M15 ATR)", DefaultValue = 0.90, MinValue = 0.30, MaxValue = 2.50, Step = 0.05, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public double MinSqueezeExpansionBodyM15Atr { get; set; }

        [Parameter("Min Expansion Body Ratio", DefaultValue = 0.55, MinValue = 0.25, MaxValue = 0.90, Step = 0.05, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public double MinSqueezeExpansionBodyRatio { get; set; }

        [Parameter("SL Multiplier (M15 ATR)", DefaultValue = 1.4, MinValue = 0.5, MaxValue = 3.0, Step = 0.1, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public double SqueezeSlM15AtrMult { get; set; }

        [Parameter("Target RR", DefaultValue = 4.5, MinValue = 1.5, MaxValue = 8.0, Step = 0.1, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public double SqueezeTargetRR { get; set; }

        [Parameter("Breakeven Trigger RR (0=Off)", DefaultValue = 1.4, MinValue = 0.0, MaxValue = 4.0, Step = 0.1, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public double SqueezeBreakevenTriggerRR { get; set; }

        [Parameter("Breakeven Buffer Ticks", DefaultValue = 10, MinValue = 0, MaxValue = 100, Step = 5, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public int BreakevenBufferTicks { get; set; }

        [Parameter("Trailing Trigger RR (0=Off)", DefaultValue = 1.8, MinValue = 0.0, MaxValue = 5.0, Step = 0.1, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public double SqueezeTrailingTriggerRR { get; set; }

        [Parameter("Trailing Distance (M5 ATR)", DefaultValue = 2.0, MinValue = 0.5, MaxValue = 5.0, Step = 0.1, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public double SqueezeTrailingM5AtrMult { get; set; }

        [Parameter("Max Hold (M5 Bars)", DefaultValue = 192, MinValue = 24, MaxValue = 500, Step = 12, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public int SqueezeMaxHoldM5Bars { get; set; }

        [Parameter("Cooldown (M5 Bars)", DefaultValue = 12, MinValue = 1, MaxValue = 72, Step = 1, Group = "3. Engine 2: M15 Volatility Squeeze")]
        public int SqueezeCooldownM5Bars { get; set; }

        #endregion

        #region Parameters — 4. Sizing & Pre-Entry Guards

        [Parameter("ATR Period", DefaultValue = 14, MinValue = 5, MaxValue = 50, Step = 1, Group = "4. Sizing & Pre-Entry Guards")]
        public int AtrPeriod { get; set; }

        [Parameter("Min SL Price ($)", DefaultValue = 10.0, MinValue = 2.0, MaxValue = 30.0, Step = 0.5, Group = "4. Sizing & Pre-Entry Guards")]
        public double MinSlPrice { get; set; }

        [Parameter("Max SL Price ($)", DefaultValue = 32.0, MinValue = 10.0, MaxValue = 80.0, Step = 1.0, Group = "4. Sizing & Pre-Entry Guards")]
        public double MaxSlPrice { get; set; }

        [Parameter("Max Spread (M5 ATR)", DefaultValue = 0.35, MinValue = 0.05, MaxValue = 2.0, Step = 0.05, Group = "4. Sizing & Pre-Entry Guards")]
        public double MaxSpreadAtr { get; set; }

        [Parameter("Max Absolute Spread ($)", DefaultValue = 1.20, MinValue = 0.10, MaxValue = 10.0, Step = 0.05, Group = "4. Sizing & Pre-Entry Guards")]
        public double MaxAbsoluteSpreadPrice { get; set; }

        [Parameter("Base Risk % Per Trade", DefaultValue = 0.75, MinValue = 0.10, MaxValue = 2.0, Step = 0.05, Group = "4. Sizing & Pre-Entry Guards")]
        public double RiskPercent { get; set; }

        [Parameter("Enable Profit Cushion Scaling", DefaultValue = true, Group = "4. Sizing & Pre-Entry Guards")]
        public bool EnableProfitCushionScaling { get; set; }

        [Parameter("Starting Account Balance ($)", DefaultValue = 100000.0, MinValue = 1000.0, MaxValue = 10000000.0, Step = 1000.0, Group = "4. Sizing & Pre-Entry Guards")]
        public double StartingAccountBalance { get; set; }

        [Parameter("Cushion Threshold %", DefaultValue = 2.0, MinValue = 0.25, MaxValue = 10.0, Step = 0.25, Group = "4. Sizing & Pre-Entry Guards")]
        public double ProfitCushionThresholdPercent { get; set; }

        [Parameter("Cushion Risk %", DefaultValue = 1.15, MinValue = 0.10, MaxValue = 2.0, Step = 0.05, Group = "4. Sizing & Pre-Entry Guards")]
        public double CushionRiskPercent { get; set; }

        [Parameter("Max Concurrent Positions", DefaultValue = 2, MinValue = 1, MaxValue = 5, Step = 1, Group = "4. Sizing & Pre-Entry Guards")]
        public int MaxConcurrentPositions { get; set; }

        [Parameter("Max Trades Per Day", DefaultValue = 6, MinValue = 1, MaxValue = 20, Step = 1, Group = "4. Sizing & Pre-Entry Guards")]
        public int MaxTradesPerDay { get; set; }

        [Parameter("Max Consec Losses/Day (0=Off)", DefaultValue = 2, MinValue = 0, MaxValue = 10, Step = 1, Group = "4. Sizing & Pre-Entry Guards")]
        public int MaxConsecutiveLossesPerDay { get; set; }

        [Parameter("Min Bars Between Trades", DefaultValue = 2, MinValue = 0, MaxValue = 30, Step = 1, Group = "4. Sizing & Pre-Entry Guards")]
        public int MinBarsBetweenTrades { get; set; }

        #endregion

        #region Parameters — 5. Dual-Clock & Zero-Breach FTMO Guardrails

        [Parameter("Daily Hard Loss Limit %", DefaultValue = 2.80, MinValue = 0.50, MaxValue = 4.50, Step = 0.10, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double DailyHardLossLimitPercent { get; set; }

        [Parameter("Daily Risk Budget Cap %", DefaultValue = 3.00, MinValue = 0.50, MaxValue = 4.50, Step = 0.10, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double DailyBudgetCapPercent { get; set; }

        [Parameter("Daily Profit Lock % (0=Off)", DefaultValue = 0.0, MinValue = 0.0, MaxValue = 10.0, Step = 0.25, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double DailyProfitLockPercent { get; set; }

        [Parameter("Account-Wide Position Risk Guard", DefaultValue = true, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public bool IncludeAllAccountPositionsInRiskGuard { get; set; }

        [Parameter("Enable 3-Tier DD Throttle", DefaultValue = true, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public bool EnableSurvivalDrawdownThrottle { get; set; }

        [Parameter("Overall DD Tier 1 %", DefaultValue = 2.0, MinValue = 0.5, MaxValue = 8.0, Step = 0.25, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double OverallDdTier1Percent { get; set; }

        [Parameter("Overall DD Tier 1 Factor", DefaultValue = 0.50, MinValue = 0.10, MaxValue = 1.0, Step = 0.05, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double OverallDdTier1Factor { get; set; }

        [Parameter("Overall DD Tier 2 %", DefaultValue = 4.0, MinValue = 1.0, MaxValue = 9.0, Step = 0.25, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double OverallDdTier2Percent { get; set; }

        [Parameter("Overall DD Tier 2 Factor", DefaultValue = 0.25, MinValue = 0.05, MaxValue = 1.0, Step = 0.05, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double OverallDdTier2Factor { get; set; }

        [Parameter("Overall DD Tier 3 %", DefaultValue = 6.0, MinValue = 2.0, MaxValue = 9.5, Step = 0.25, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double OverallDdTier3Percent { get; set; }

        [Parameter("Overall DD Tier 3 Factor", DefaultValue = 0.12, MinValue = 0.05, MaxValue = 1.0, Step = 0.02, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double OverallDdTier3Factor { get; set; }

        [Parameter("Peak DD Throttle %", DefaultValue = 4.5, MinValue = 1.0, MaxValue = 15.0, Step = 0.5, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double PeakDdThrottlePercent { get; set; }

        [Parameter("Peak DD Throttle Factor", DefaultValue = 0.50, MinValue = 0.10, MaxValue = 1.0, Step = 0.05, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double PeakDdThrottleFactor { get; set; }

        [Parameter("Challenge Target Lock % (0=Off)", DefaultValue = 0.0, MinValue = 0.0, MaxValue = 20.0, Step = 0.1, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public double ChallengeTargetLockPercent { get; set; }

        [Parameter("Min Trading Days For Lock", DefaultValue = 4, MinValue = 1, MaxValue = 10, Step = 1, Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public int MinTradingDaysForTargetLock { get; set; }

        [Parameter("Bot Label", DefaultValue = "SSQ_XAU_FTMO", Group = "5. Dual-Clock & Zero-Breach FTMO Guardrails")]
        public string BotLabel { get; set; }

        #endregion

        #region Parameters — 6. On-Chart Visuals & HUD

        [Parameter("Enable Chart Visuals & HUD", DefaultValue = true, Group = "6. On-Chart Visuals & HUD")]
        public bool EnableChartVisuals { get; set; }

        [Parameter("Show HUD At Top-Right", DefaultValue = true, Group = "6. On-Chart Visuals & HUD")]
        public bool ShowHudAtTopRight { get; set; }

        #endregion

        #region Runtime State

        private Bars _m15Bars;
        private Bars _h1Bars;
        private AverageTrueRange _m5Atr;
        private AverageTrueRange _m15Atr;
        private AverageTrueRange _h1Atr;
        private TimeSpan _primaryDuration;
        private readonly TimeSpan _m15Duration = TimeSpan.FromMinutes(15);
        private readonly TimeSpan _h1Duration = TimeSpan.FromHours(1);

        private string _effectiveLabel;
        private string _visualPrefix;
        private DateTime _lastProcessedClosedBarOpenUtc = DateTime.MinValue;
        private int _lastProcessedM15Index = -1;
        private int _closedBarCounter;
        private int _lastShanghaiTradeBar = -9999;
        private int _lastSqueezeTradeBar = -9999;
        private int _lastAnyTradeBar = -9999;

        private DateTime _currentPragueDate;
        private DateTime _pragueDayStartUtc;
        private double _pragueDayStartEquity;
        private double _pragueDailyRealized;

        private DateTime _currentVnDate;
        private DateTime _vnDayStartUtc;
        private double _vnDayStartEquity;
        private double _vnDailyRealized;

        private double _peakEquity;
        private int _tradesToday;
        private int _consecLossesToday;
        private readonly HashSet<DateTime> _activeTradingDaysPrague = new HashSet<DateTime>();
        private readonly HashSet<int> _countedPositionIdsToday = new HashSet<int>();
        private DualClockProtectionState _protection = new DualClockProtectionState();
        private readonly Dictionary<int, TrackedPositionState> _trackedPositions = new Dictionary<int, TrackedPositionState>();

        private Border _hudBorder;
        private TextBlock _hudText;
        private DateTime _lastHudRefreshUtc = DateTime.MinValue;
        private readonly HashSet<string> _drawnObjects = new HashSet<string>(StringComparer.Ordinal);
        private string _lastH1BiasText = "Neutral";
        private double _lastH1Er;

        #endregion

        protected override void OnStart()
        {
            _effectiveLabel = string.IsNullOrWhiteSpace(BotLabel) ? "SSQ_XAU_FTMO" : BotLabel.Trim();
            _visualPrefix = "SSQHUD_" + _effectiveLabel + "_" + SymbolName;

            if (TimeFrame != TimeFrame.Minute5)
                Print("[INIT_WARN] Chart timeframe is {0}; this cBot is calibrated for M5 execution.", TimeFrame);

            _m15Bars = TimeFrame == TimeFrame.Minute15 ? Bars : MarketData.GetBars(TimeFrame.Minute15, SymbolName);
            _h1Bars = TimeFrame == TimeFrame.Hour ? Bars : MarketData.GetBars(TimeFrame.Hour, SymbolName);

            _m5Atr = Indicators.AverageTrueRange(Bars, AtrPeriod, MovingAverageType.WilderSmoothing);
            _m15Atr = Indicators.AverageTrueRange(_m15Bars, AtrPeriod, MovingAverageType.WilderSmoothing);
            _h1Atr = Indicators.AverageTrueRange(_h1Bars, AtrPeriod, MovingAverageType.WilderSmoothing);
            ShanghaiSqueezeStrategyCore.TryResolveTimeFrameDuration(TimeFrame, out _primaryDuration);

            var utcNow = EnsureUtc(Server.Time);
            var pBounds = ShanghaiSqueezeStrategyCore.GetPragueTradingDayBoundsUtc(utcNow);
            var vBounds = ShanghaiSqueezeStrategyCore.GetVietnamTradingDayBoundsUtc(utcNow);
            _currentPragueDate = pBounds.TradingDate;
            _pragueDayStartUtc = pBounds.DayStartUtc;
            _currentVnDate = vBounds.TradingDate;
            _vnDayStartUtc = vBounds.DayStartUtc;

            _peakEquity = Math.Max(StartingAccountBalance, Account.Equity);
            RecoverStateOnStart(utcNow);

            Positions.Closed += OnPositionClosed;
            if (EnableChartVisuals)
                InitializeHud();

            EvaluateProtection(utcNow);
            RefreshVisuals(utcNow, force: true);
        }

        protected override void OnStop()
        {
            Positions.Closed -= OnPositionClosed;
            ClearVisuals();
            Print("[STOP] {0} | PragueDate={1:yyyy-MM-dd} | TradesToday={2} | PragueDD={3:F2}% | VnDD={4:F2}%",
                _effectiveLabel, _currentPragueDate, _tradesToday, _protection.PragueDailyDdPercent, _protection.VnDailyDdPercent);
        }

        protected override void OnTick()
        {
            var utcNow = EnsureUtc(Server.Time);
            EnsureCurrentTradingDays(utcNow);
            EnsureTrackedPositionsSynced();

            if (Account.Equity > _peakEquity)
                _peakEquity = Account.Equity;

            if (EvaluateProtection(utcNow))
            {
                string reason = _protection.IsChallengeTargetLocked ? "CHALLENGE_TARGET_LOCK"
                    : _protection.IsDailyProfitLocked ? "DAILY_PROFIT_LOCK"
                    : _protection.IsPragueLossHalted ? "PRAGUE_DAILY_HALT"
                    : "VN_DAILY_HALT";
                CloseAllManagedPositions(utcNow, reason);
                RefreshVisuals(utcNow, force: false);
                return;
            }

            ManageOpenPositionsOnTick(utcNow);
            RefreshVisuals(utcNow, force: false);
        }

        protected override void OnBarClosed()
        {
            var utcNow = EnsureUtc(Server.Time);
            EnsureCurrentTradingDays(utcNow);
            EnsureTrackedPositionsSynced();

            if (EvaluateProtection(utcNow))
            {
                CloseAllManagedPositions(utcNow, "PROTECTION_HALT");
                RefreshVisuals(utcNow, force: true);
                return;
            }

            int closedOffset = ResolveClosedBarOffset(utcNow);
            if (Bars.Count <= closedOffset + 2)
                return;

            DateTime closedBarOpenUtc = EnsureUtc(Bars.OpenTimes.Last(closedOffset));
            if (closedBarOpenUtc <= _lastProcessedClosedBarOpenUtc)
                return;
            _lastProcessedClosedBarOpenUtc = closedBarOpenUtc;
            _closedBarCounter++;

            if (Bars.Count < closedOffset + AtrPeriod + 4)
                return;
            double m5Atr = _m5Atr.Result.Last(closedOffset);
            if (!double.IsFinite(m5Atr) || m5Atr <= 0.0)
                return;

            var p = BuildParamsSnapshot();
            ManageOpenPositionsOnClosedBar(utcNow, closedOffset, m5Atr);

            DateTime closedBarCloseUtc = _primaryDuration > TimeSpan.Zero ? closedBarOpenUtc + _primaryDuration : utcNow;
            int closedH1Idx = ShanghaiSqueezeStrategyCore.FindLastClosedHtfIndex(_h1Bars.OpenTimes, _h1Bars.Count, closedBarCloseUtc, _h1Duration);
            int closedM15Idx = ShanghaiSqueezeStrategyCore.FindLastClosedHtfIndex(_m15Bars.OpenTimes, _m15Bars.Count, closedBarCloseUtc, _m15Duration);

            if (closedH1Idx < Math.Max(H1SlowEmaPeriod + 5, 55) || closedM15Idx < Math.Max(AtrPeriod + 15, 30))
                return;

            double m15Atr = _m15Atr.Result[closedM15Idx];
            double h1Atr = _h1Atr.Result[closedH1Idx];
            if (!double.IsFinite(m15Atr) || m15Atr <= 0.0 || !double.IsFinite(h1Atr) || h1Atr <= 0.0)
                return;

            var h1Slice = CollectClosedBarsRange(_h1Bars, Math.Max(0, closedH1Idx - 119), closedH1Idx);
            var m15Slice = CollectClosedBarsRange(_m15Bars, Math.Max(0, closedM15Idx - 59), closedM15Idx);
            int m5EndIdx = Bars.Count - 1 - closedOffset;
            int m5StartIdx = Math.Max(0, m5EndIdx - 320);
            var m5Slice = CollectClosedBarsRange(Bars, m5StartIdx, m5EndIdx);

            var h1Ema20 = ShanghaiSqueezeStrategyCore.ComputeEma(h1Slice, p.H1FastEmaPeriod);
            var h1Ema50 = ShanghaiSqueezeStrategyCore.ComputeEma(h1Slice, p.H1SlowEmaPeriod);
            int hLast = h1Slice.Count - 1;
            _lastH1BiasText = h1Slice[hLast].Close > h1Ema20[hLast] && h1Ema20[hLast] > h1Ema50[hLast] ? "Bullish"
                : h1Slice[hLast].Close < h1Ema20[hLast] && h1Ema20[hLast] < h1Ema50[hLast] ? "Bearish"
                : "Neutral";
            _lastH1Er = ShanghaiSqueezeStrategyCore.ComputeKaufmanEfficiencyRatio(h1Slice, p.KaufmanErPeriod);

            bool isNewM15Close = closedM15Idx != _lastProcessedM15Index;
            _lastProcessedM15Index = closedM15Idx;

            var managedPositions = Positions.FindAll(_effectiveLabel, SymbolName);
            bool blocked = _protection.IsAnyHalted ||
                           managedPositions.Length >= MaxConcurrentPositions ||
                           _tradesToday >= MaxTradesPerDay ||
                           (MaxConsecutiveLossesPerDay > 0 && _consecLossesToday >= MaxConsecutiveLossesPerDay) ||
                           (MinH1KaufmanEr > 0.0 && _lastH1Er < MinH1KaufmanEr) ||
                           (MinBarsBetweenTrades > 0 && (_closedBarCounter - _lastAnyTradeBar) < MinBarsBetweenTrades) ||
                           !Symbol.MarketHours.IsOpened();

            if (!blocked)
            {
                StrategySignal signal = null;

                if (p.EnableShanghaiBoxEngine && (_closedBarCounter - _lastShanghaiTradeBar) >= p.ShanghaiCooldownM5Bars)
                {
                    if (ShanghaiSqueezeStrategyCore.TryComputePriorShanghaiBox(m5Slice, closedBarCloseUtc.Date, p.ShanghaiBoxStartHourUtc, out double boxH, out double boxL))
                    {
                        DrawShanghaiBoxVisual(closedBarCloseUtc.Date, boxH, boxL);
                        signal = ShanghaiSqueezeStrategyCore.EvaluateShanghaiBoxBreakout(m5Slice, closedBarCloseUtc, boxH, boxL, m15Atr, h1Atr, p);
                    }
                }

                if (signal == null && p.EnableM15SqueezeEngine && isNewM15Close && (_closedBarCounter - _lastSqueezeTradeBar) >= p.SqueezeCooldownM5Bars)
                {
                    signal = ShanghaiSqueezeStrategyCore.EvaluateM15Squeeze(
                        m5Slice[^1], m15Slice, h1Slice, h1Ema20[^1], h1Ema50[^1], closedBarCloseUtc, m15Atr, p);
                }

                if (signal != null)
                    TryExecuteSignal(signal, m5Atr, p);
            }

            RefreshVisuals(utcNow, force: true);
        }

        #region Risk, Recovery & Execution

        private ShanghaiSqueezeParams BuildParamsSnapshot()
        {
            return new ShanghaiSqueezeParams
            {
                EnableShanghaiBoxEngine = EnableShanghaiBoxEngine,
                ShanghaiBoxStartHourUtc = ShanghaiBoxStartHourUtc,
                ShanghaiBoxBreakoutEndHourUtc = ShanghaiBoxBreakoutEndHourUtc,
                EnableM15SqueezeEngine = EnableM15SqueezeEngine,
                LondonBlackoutStartHourUtc = LondonBlackoutStartHourUtc,
                LondonBlackoutEndHourUtc = LondonBlackoutEndHourUtc,
                RolloverBlackoutStartHourUtc = RolloverBlackoutStartHourUtc,
                KaufmanErPeriod = KaufmanErPeriod,
                MinH1KaufmanEr = MinH1KaufmanEr,
                MaxShanghaiBoxH1Atr = MaxShanghaiBoxH1Atr,
                ShanghaiBreakoutMinBodyRatio = ShanghaiBreakoutMinBodyRatio,
                ShanghaiSlM15AtrMult = ShanghaiSlM15AtrMult,
                ShanghaiTargetRR = ShanghaiTargetRR,
                ShanghaiMaxHoldM5Bars = ShanghaiMaxHoldM5Bars,
                ShanghaiCooldownM5Bars = ShanghaiCooldownM5Bars,
                H1FastEmaPeriod = H1FastEmaPeriod,
                H1SlowEmaPeriod = H1SlowEmaPeriod,
                SqueezeLookbackBarsM15 = SqueezeLookbackBarsM15,
                MaxSqueezeRangeM15Atr = MaxSqueezeRangeM15Atr,
                MinSqueezeExpansionBodyM15Atr = MinSqueezeExpansionBodyM15Atr,
                MinSqueezeExpansionBodyRatio = MinSqueezeExpansionBodyRatio,
                SqueezeSlM15AtrMult = SqueezeSlM15AtrMult,
                SqueezeTargetRR = SqueezeTargetRR,
                SqueezeBreakevenTriggerRR = SqueezeBreakevenTriggerRR,
                BreakevenBufferTicks = BreakevenBufferTicks,
                SqueezeTrailingTriggerRR = SqueezeTrailingTriggerRR,
                SqueezeTrailingM5AtrMult = SqueezeTrailingM5AtrMult,
                SqueezeMaxHoldM5Bars = SqueezeMaxHoldM5Bars,
                SqueezeCooldownM5Bars = SqueezeCooldownM5Bars,
                AtrPeriod = AtrPeriod,
                MinSlPrice = MinSlPrice,
                MaxSlPrice = MaxSlPrice,
                MaxSpreadAtr = MaxSpreadAtr,
                MaxAbsoluteSpreadPrice = MaxAbsoluteSpreadPrice,
                RiskPercent = RiskPercent,
                EnableProfitCushionScaling = EnableProfitCushionScaling,
                StartingAccountBalance = StartingAccountBalance,
                ProfitCushionThresholdPercent = ProfitCushionThresholdPercent,
                CushionRiskPercent = CushionRiskPercent,
                MaxConcurrentPositions = MaxConcurrentPositions,
                MaxTradesPerDay = MaxTradesPerDay,
                MaxConsecutiveLossesPerDay = MaxConsecutiveLossesPerDay,
                MinBarsBetweenTrades = MinBarsBetweenTrades,
                DailyHardLossLimitPercent = DailyHardLossLimitPercent,
                DailyBudgetCapPercent = DailyBudgetCapPercent,
                DailyProfitLockPercent = DailyProfitLockPercent,
                IncludeAllAccountPositionsInRiskGuard = IncludeAllAccountPositionsInRiskGuard,
                EnableSurvivalDrawdownThrottle = EnableSurvivalDrawdownThrottle,
                OverallDdTier1Percent = OverallDdTier1Percent,
                OverallDdTier1Factor = OverallDdTier1Factor,
                OverallDdTier2Percent = OverallDdTier2Percent,
                OverallDdTier2Factor = OverallDdTier2Factor,
                OverallDdTier3Percent = OverallDdTier3Percent,
                OverallDdTier3Factor = OverallDdTier3Factor,
                PeakDdThrottlePercent = PeakDdThrottlePercent,
                PeakDdThrottleFactor = PeakDdThrottleFactor,
                ChallengeTargetLockPercent = ChallengeTargetLockPercent,
                MinTradingDaysForTargetLock = MinTradingDaysForTargetLock,
                BotLabel = _effectiveLabel,
                EnableChartVisuals = EnableChartVisuals,
                ShowHudAtTopRight = ShowHudAtTopRight
            };
        }

        private void RecoverStateOnStart(DateTime utcNow)
        {
            _trackedPositions.Clear();
            _countedPositionIdsToday.Clear();
            _activeTradingDaysPrague.Clear();

            double pragueRealized = 0.0;
            double vnRealized = 0.0;
            var seenEntries = new HashSet<DateTime>();

            foreach (var deal in History)
            {
                bool match = IncludeAllAccountPositionsInRiskGuard
                    ? string.Equals(deal.SymbolName, SymbolName, StringComparison.Ordinal)
                    : string.Equals(deal.SymbolName, SymbolName, StringComparison.Ordinal) &&
                      string.Equals(deal.Label, _effectiveLabel, StringComparison.Ordinal);
                if (!match) continue;

                DateTime entryUtc = EnsureUtc(deal.EntryTime);
                DateTime closeUtc = EnsureUtc(deal.ClosingTime);
                if (string.Equals(deal.Label, _effectiveLabel, StringComparison.Ordinal))
                    _activeTradingDaysPrague.Add(ShanghaiSqueezeStrategyCore.GetPragueTradingDayBoundsUtc(entryUtc).TradingDate);

                if (closeUtc >= _pragueDayStartUtc) pragueRealized += deal.NetProfit;
                if (closeUtc >= _vnDayStartUtc) vnRealized += deal.NetProfit;

                if (string.Equals(deal.Label, _effectiveLabel, StringComparison.Ordinal) &&
                    entryUtc >= _pragueDayStartUtc && _countedPositionIdsToday.Add(deal.PositionId) && seenEntries.Add(entryUtc))
                {
                    _tradesToday++;
                }
            }

            double openNetAll = 0.0;
            foreach (var pos in Positions)
            {
                if (!string.Equals(pos.SymbolName, SymbolName, StringComparison.Ordinal))
                    continue;
                if (IncludeAllAccountPositionsInRiskGuard || string.Equals(pos.Label, _effectiveLabel, StringComparison.Ordinal))
                    openNetAll += pos.NetProfit;

                if (!string.Equals(pos.Label, _effectiveLabel, StringComparison.Ordinal))
                    continue;

                DateTime et = EnsureUtc(pos.EntryTime);
                _activeTradingDaysPrague.Add(ShanghaiSqueezeStrategyCore.GetPragueTradingDayBoundsUtc(et).TradingDate);
                if (et >= _pragueDayStartUtc && _countedPositionIdsToday.Add(pos.Id) && seenEntries.Add(et))
                    _tradesToday++;
                EnsureTrackedPosition(pos);
            }

            _pragueDailyRealized = pragueRealized;
            _vnDailyRealized = vnRealized;
            _pragueDayStartEquity = Math.Max(1.0, Account.Equity - (pragueRealized + openNetAll));
            _vnDayStartEquity = Math.Max(1.0, Account.Equity - (vnRealized + openNetAll));
        }

        private void EnsureCurrentTradingDays(DateTime utcNow)
        {
            var pBounds = ShanghaiSqueezeStrategyCore.GetPragueTradingDayBoundsUtc(utcNow);
            if (pBounds.TradingDate > _currentPragueDate)
            {
                _currentPragueDate = pBounds.TradingDate;
                _pragueDayStartUtc = pBounds.DayStartUtc;
                _pragueDayStartEquity = Account.Equity;
                _pragueDailyRealized = 0.0;
                _tradesToday = 0;
                _consecLossesToday = 0;
                _countedPositionIdsToday.Clear();
                _protection = new DualClockProtectionState();
            }

            var vBounds = ShanghaiSqueezeStrategyCore.GetVietnamTradingDayBoundsUtc(utcNow);
            if (vBounds.TradingDate > _currentVnDate)
            {
                _currentVnDate = vBounds.TradingDate;
                _vnDayStartUtc = vBounds.DayStartUtc;
                _vnDayStartEquity = Account.Equity;
                _vnDailyRealized = 0.0;
                if (!_protection.IsPragueLossHalted && !_protection.IsChallengeTargetLocked)
                    _protection.IsVnLossHalted = false;
            }
        }

        private bool EvaluateProtection(DateTime utcNow)
        {
            var p = BuildParamsSnapshot();
            double eq = Account.Equity;
            double pDd = _pragueDayStartEquity > 0.0
                ? Math.Max(((_pragueDayStartEquity - eq) / StartingAccountBalance) * 100.0, ((_pragueDayStartEquity - eq) / _pragueDayStartEquity) * 100.0)
                : 0.0;
            double vDd = _vnDayStartEquity > 0.0
                ? Math.Max(((_vnDayStartEquity - eq) / StartingAccountBalance) * 100.0, ((_vnDayStartEquity - eq) / _vnDayStartEquity) * 100.0)
                : 0.0;

            bool pHalt = _protection.IsPragueLossHalted || pDd >= p.DailyHardLossLimitPercent;
            bool vHalt = _protection.IsVnLossHalted || vDd >= p.DailyHardLossLimitPercent;
            double pGainPct = StartingAccountBalance > 0.0 ? ((eq - _pragueDayStartEquity) / StartingAccountBalance) * 100.0 : 0.0;
            bool dLock = _protection.IsDailyProfitLocked || (p.DailyProfitLockPercent > 0.0 && pGainPct >= p.DailyProfitLockPercent);

            double totalGainPct = StartingAccountBalance > 0.0 ? ((eq - StartingAccountBalance) / StartingAccountBalance) * 100.0 : 0.0;
            bool cLock = _protection.IsChallengeTargetLocked ||
                         (p.ChallengeTargetLockPercent > 0.0 && _activeTradingDaysPrague.Count >= p.MinTradingDaysForTargetLock && totalGainPct >= p.ChallengeTargetLockPercent);

            _protection = new DualClockProtectionState
            {
                IsPragueLossHalted = pHalt,
                IsVnLossHalted = vHalt,
                IsDailyProfitLocked = dLock,
                IsChallengeTargetLocked = cLock,
                PragueDailyDdPercent = Math.Max(0.0, pDd),
                VnDailyDdPercent = Math.Max(0.0, vDd),
                PragueDailyPnlDollars = eq - _pragueDayStartEquity
            };
            return _protection.IsAnyHalted;
        }

        private double ComputeCurrentPortfolioOpenRiskPercent()
        {
            double riskDollars = 0.0;
            double pipValPerUnit = Symbol.PipSize > 0.0 ? Symbol.PipValue / Symbol.PipSize : 1.0;
            foreach (var pos in Positions)
            {
                if (!string.Equals(pos.SymbolName, SymbolName, StringComparison.Ordinal))
                    continue;
                if (!IncludeAllAccountPositionsInRiskGuard && !string.Equals(pos.Label, _effectiveLabel, StringComparison.Ordinal))
                    continue;
                if (!pos.StopLoss.HasValue)
                    continue;

                double remDist = pos.TradeType == TradeType.Buy
                    ? Math.Max(0.0, pos.EntryPrice - pos.StopLoss.Value)
                    : Math.Max(0.0, pos.StopLoss.Value - pos.EntryPrice);
                riskDollars += remDist * pipValPerUnit * pos.VolumeInUnits;
            }
            return StartingAccountBalance > 0.0 ? (riskDollars / StartingAccountBalance) * 100.0 : 0.0;
        }

        private void TryExecuteSignal(StrategySignal signal, double m5Atr, ShanghaiSqueezeParams p)
        {
            if (!ShanghaiSqueezeStrategyCore.PassesSpreadGate(Symbol.Ask, Symbol.Bid, m5Atr, p.MaxSpreadAtr, p.MaxAbsoluteSpreadPrice, out double spread))
            {
                Print("[SKIP_SPREAD] {0} {1} spread={2:F3}", signal.Engine, signal.Direction, spread);
                return;
            }

            double openRiskPct = ComputeCurrentPortfolioOpenRiskPercent();
            double dailyUsedPct = Math.Max(_protection.PragueDailyDdPercent, _protection.VnDailyDdPercent);
            double effectiveRisk = ShanghaiSqueezeStrategyCore.ComputeEffectiveRiskPercent(
                Account.Equity, _peakEquity, _protection.PragueDailyPnlDollars, dailyUsedPct, openRiskPct, p);

            if (effectiveRisk <= 0.0)
            {
                Print("[SKIP_BUDGET] {0} dailyUsed={1:F2}% openRisk={2:F2}%", signal.Engine, dailyUsedPct, openRiskPct);
                return;
            }

            double actualEntry = signal.Direction == TradeType.Buy ? Symbol.Ask : Symbol.Bid;
            var sizing = ShanghaiSqueezeStrategyCore.CalculateOrderSizing(
                signal.Direction, actualEntry, signal.RawStopLossPrice, signal.TargetRR,
                p.MinSlPrice, p.MaxSlPrice, Account.Equity, effectiveRisk,
                Symbol.PipSize, Symbol.PipValue, Symbol.TickSize,
                Symbol.VolumeInUnitsMin, Symbol.VolumeInUnitsMax, Symbol.VolumeInUnitsStep, Account.FreeMargin,
                v => Symbol.NormalizeVolumeInUnits(v, RoundingMode.Down),
                (dir, vol) => Symbol.GetEstimatedMargin(dir, vol),
                signal.Engine, signal.MaxHoldM5Bars);

            if (!sizing.IsValid)
            {
                Print("[SKIP_SIZING] {0} {1}: {2}", signal.Engine, signal.Direction, sizing.RejectionReason);
                return;
            }

            var res = ExecuteMarketOrder(signal.Direction, SymbolName, sizing.VolumeInUnits, _effectiveLabel, sizing.SlPips, sizing.TpPips, sizing.Comment);
            if (!res.IsSuccessful || res.Position == null)
            {
                Print("[ORDER_FAIL] {0} {1}: {2}", signal.Engine, signal.Direction, res.Error);
                return;
            }

            var pos = res.Position;
            _lastAnyTradeBar = _closedBarCounter;
            if (signal.Engine == EngineKind.ShanghaiBox) _lastShanghaiTradeBar = _closedBarCounter;
            else if (signal.Engine == EngineKind.M15Squeeze) _lastSqueezeTradeBar = _closedBarCounter;

            _activeTradingDaysPrague.Add(_currentPragueDate);
            if (_countedPositionIdsToday.Add(pos.Id))
                _tradesToday++;

            double actualSl = pos.StopLoss ?? sizing.StopLossPrice;
            _trackedPositions[pos.Id] = new TrackedPositionState
            {
                PositionId = pos.Id,
                Engine = signal.Engine,
                EntryUtc = EnsureUtc(pos.EntryTime),
                InitialRiskPrice = Math.Abs(pos.EntryPrice - actualSl),
                BreakevenTriggerRR = signal.BreakevenTriggerRR,
                TrailingTriggerRR = signal.TrailingTriggerRR,
                TrailingM5AtrMult = signal.TrailingM5AtrMult,
                MaxHoldM5Bars = signal.MaxHoldM5Bars,
                LastModifyAttemptUtc = DateTime.MinValue,
                LastCloseAttemptUtc = DateTime.MinValue
            };

            Print("[EXEC] Pos#{0} {1} {2} | Vol={3:F0} | Risk={4:F2}% | Entry={5} | SL={6} | TP={7}",
                pos.Id, signal.Engine, pos.TradeType, pos.VolumeInUnits, effectiveRisk,
                FormatPrice(pos.EntryPrice), FormatPrice(actualSl), FormatPrice(pos.TakeProfit ?? sizing.TakeProfitPrice));
        }

        private void OnPositionClosed(PositionClosedEventArgs args)
        {
            var pos = args?.Position;
            if (pos == null || !string.Equals(pos.SymbolName, SymbolName, StringComparison.Ordinal))
                return;
            if (string.Equals(pos.Label, _effectiveLabel, StringComparison.Ordinal))
            {
                _trackedPositions.Remove(pos.Id);
                if (pos.NetProfit < 0.0) _consecLossesToday++;
                else if (pos.NetProfit > 0.0) _consecLossesToday = 0;
            }

            double pReal = 0.0, vReal = 0.0;
            foreach (var d in History)
            {
                bool match = IncludeAllAccountPositionsInRiskGuard
                    ? string.Equals(d.SymbolName, SymbolName, StringComparison.Ordinal)
                    : string.Equals(d.SymbolName, SymbolName, StringComparison.Ordinal) &&
                      string.Equals(d.Label, _effectiveLabel, StringComparison.Ordinal);
                if (!match) continue;
                DateTime ct = EnsureUtc(d.ClosingTime);
                if (ct >= _pragueDayStartUtc) pReal += d.NetProfit;
                if (ct >= _vnDayStartUtc) vReal += d.NetProfit;
            }
            _pragueDailyRealized = pReal;
            _vnDailyRealized = vReal;
        }

        private void ManageOpenPositionsOnTick(DateTime utcNow)
        {
            if (!Symbol.MarketHours.IsOpened()) return;
            foreach (var pos in Positions.FindAll(_effectiveLabel, SymbolName))
            {
                if (!_trackedPositions.TryGetValue(pos.Id, out var st) || st.InitialRiskPrice <= 0.0) continue;
                double fav = pos.TradeType == TradeType.Buy ? Symbol.Bid - pos.EntryPrice : pos.EntryPrice - Symbol.Ask;
                if (!double.IsFinite(fav)) continue;
                st.MaxFavorableR = Math.Max(st.MaxFavorableR, fav / st.InitialRiskPrice);

                if (st.BreakevenTriggerRR > 0.0 && !st.BreakevenMoved && fav >= st.BreakevenTriggerRR * st.InitialRiskPrice)
                {
                    double rawBe = pos.TradeType == TradeType.Buy
                        ? pos.EntryPrice + (BreakevenBufferTicks * Symbol.TickSize)
                        : pos.EntryPrice - (BreakevenBufferTicks * Symbol.TickSize);
                    double bePx = AlignPriceToTick(rawBe);
                    bool already = pos.StopLoss.HasValue && (pos.TradeType == TradeType.Buy
                        ? pos.StopLoss.Value >= bePx - Symbol.TickSize * 0.5
                        : pos.StopLoss.Value <= bePx + Symbol.TickSize * 0.5);
                    if (already) { st.BreakevenMoved = true; continue; }

                    bool valid = pos.TradeType == TradeType.Buy ? bePx < Symbol.Bid : bePx > Symbol.Ask;
                    if (valid && utcNow - st.LastModifyAttemptUtc >= ActionRetryCooldown)
                    {
                        st.LastModifyAttemptUtc = utcNow;
                        if (pos.ModifyStopLossPrice(bePx).IsSuccessful)
                            st.BreakevenMoved = true;
                    }
                }
            }
        }

        private void ManageOpenPositionsOnClosedBar(DateTime utcNow, int closedOffset, double m5Atr)
        {
            if (!Symbol.MarketHours.IsOpened() || Bars.Count <= closedOffset) return;
            var closedBar = ToBarSnapshot(Bars, Bars.Count - 1 - closedOffset);

            foreach (var pos in Positions.FindAll(_effectiveLabel, SymbolName))
            {
                if (!_trackedPositions.TryGetValue(pos.Id, out var st) || st.InitialRiskPrice <= 0.0) continue;

                double elapsedBars = _primaryDuration > TimeSpan.Zero
                    ? (utcNow - st.EntryUtc).TotalSeconds / _primaryDuration.TotalSeconds
                    : 0.0;

                if (st.MaxHoldM5Bars > 0 && elapsedBars >= st.MaxHoldM5Bars)
                {
                    if (utcNow - st.LastCloseAttemptUtc >= ActionRetryCooldown)
                    {
                        st.LastCloseAttemptUtc = utcNow;
                        ClosePosition(pos);
                    }
                    continue;
                }

                double barFav = pos.TradeType == TradeType.Buy ? closedBar.High - pos.EntryPrice : pos.EntryPrice - closedBar.Low;
                if (double.IsFinite(barFav))
                    st.MaxFavorableR = Math.Max(st.MaxFavorableR, barFav / st.InitialRiskPrice);

                if (st.TrailingTriggerRR > 0.0 && st.MaxFavorableR >= st.TrailingTriggerRR && st.TrailingM5AtrMult > 0.0)
                {
                    double rawSl = pos.TradeType == TradeType.Buy
                        ? closedBar.Close - (st.TrailingM5AtrMult * m5Atr)
                        : closedBar.Close + (st.TrailingM5AtrMult * m5Atr);
                    double newSl = AlignPriceToTick(rawSl);
                    bool better = !pos.StopLoss.HasValue || (pos.TradeType == TradeType.Buy ? newSl > pos.StopLoss.Value : newSl < pos.StopLoss.Value);
                    bool valid = pos.TradeType == TradeType.Buy ? newSl < Symbol.Bid : newSl > Symbol.Ask;
                    if (better && valid && utcNow - st.LastModifyAttemptUtc >= ActionRetryCooldown)
                    {
                        st.LastModifyAttemptUtc = utcNow;
                        if (pos.ModifyStopLossPrice(newSl).IsSuccessful)
                        {
                            if (pos.TradeType == TradeType.Buy ? newSl >= pos.EntryPrice : newSl <= pos.EntryPrice)
                                st.BreakevenMoved = true;
                        }
                    }
                }
            }
        }

        private void CloseAllManagedPositions(DateTime utcNow, string reason)
        {
            if (!Symbol.MarketHours.IsOpened()) return;
            foreach (var pos in Positions.FindAll(_effectiveLabel, SymbolName))
            {
                _trackedPositions.TryGetValue(pos.Id, out var st);
                if (st != null && utcNow - st.LastCloseAttemptUtc < ActionRetryCooldown) continue;
                if (st != null) st.LastCloseAttemptUtc = utcNow;
                if (ClosePosition(pos).IsSuccessful)
                    Print("[FORCE_CLOSE] Pos#{0} ({1})", pos.Id, reason);
            }
        }

        private void EnsureTrackedPositionsSynced()
        {
            foreach (var pos in Positions.FindAll(_effectiveLabel, SymbolName))
                EnsureTrackedPosition(pos);
        }

        private void EnsureTrackedPosition(Position pos)
        {
            if (_trackedPositions.ContainsKey(pos.Id)) return;
            ShanghaiSqueezeStrategyCore.TryParseCommentMetadata(pos.Comment, out var engine, out double riskPx, out int maxHold);
            if (riskPx <= 0.0 && pos.StopLoss.HasValue)
                riskPx = Math.Abs(pos.EntryPrice - pos.StopLoss.Value);

            _trackedPositions[pos.Id] = new TrackedPositionState
            {
                PositionId = pos.Id,
                Engine = engine,
                EntryUtc = EnsureUtc(pos.EntryTime),
                InitialRiskPrice = riskPx,
                BreakevenTriggerRR = engine == EngineKind.M15Squeeze ? SqueezeBreakevenTriggerRR : 0.0,
                TrailingTriggerRR = engine == EngineKind.M15Squeeze ? SqueezeTrailingTriggerRR : 0.0,
                TrailingM5AtrMult = engine == EngineKind.M15Squeeze ? SqueezeTrailingM5AtrMult : 0.0,
                MaxHoldM5Bars = maxHold > 0 ? maxHold : (engine == EngineKind.M15Squeeze ? SqueezeMaxHoldM5Bars : ShanghaiMaxHoldM5Bars)
            };
        }

        private int ResolveClosedBarOffset(DateTime utcNow)
        {
            if (Bars.Count == 0) return 1;
            return ShanghaiSqueezeStrategyCore.ResolveLastClosedBarOffset(EnsureUtc(Bars.OpenTimes.Last(0)), utcNow, _primaryDuration);
        }

        private static List<BarSnapshot> CollectClosedBarsRange(Bars bars, int startIdx, int endIdx)
        {
            var list = new List<BarSnapshot>(Math.Max(1, endIdx - startIdx + 1));
            for (int i = startIdx; i <= endIdx; i++)
                list.Add(ToBarSnapshot(bars, i));
            return list;
        }

        private static BarSnapshot ToBarSnapshot(Bars bars, int idx) => new BarSnapshot
        {
            OpenTimeUtc = EnsureUtc(bars.OpenTimes[idx]),
            Open = bars.OpenPrices[idx],
            High = bars.HighPrices[idx],
            Low = bars.LowPrices[idx],
            Close = bars.ClosePrices[idx],
            TickVolume = bars.TickVolumes[idx]
        };

        private double AlignPriceToTick(double price)
        {
            double tick = Symbol.TickSize > 0.0 ? Symbol.TickSize : 0.01;
            return Math.Round(price / tick, MidpointRounding.AwayFromZero) * tick;
        }

        private string FormatPrice(double price) =>
            price.ToString("F" + Symbol.Digits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);

        private static DateTime EnsureUtc(DateTime dt) =>
            dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc);

        #endregion

        #region Chart Visuals & Dual-Clock FTMO HUD

        private void InitializeHud()
        {
            _hudText = new TextBlock { FontSize = 11, ForegroundColor = Color.WhiteSmoke, Margin = new Thickness(10, 8, 10, 8) };
            _hudBorder = new Border
            {
                Child = _hudText,
                BackgroundColor = Color.FromArgb(220, 16, 20, 26),
                BorderColor = Color.FromArgb(180, 212, 175, 55),
                BorderThickness = 1,
                CornerRadius = 4,
                VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = ShowHudAtTopRight ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                Margin = 12
            };
            Chart.AddControl(_hudBorder);
        }

        private void DrawShanghaiBoxVisual(DateTime utcDate, double boxH, double boxL)
        {
            if (!EnableChartVisuals) return;
            string name = _visualPrefix + ":BOX:" + utcDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            DateTime t0 = utcDate.AddDays(-1).AddHours(ShanghaiBoxStartHourUtc);
            DateTime t1 = utcDate.AddHours(ShanghaiBoxBreakoutEndHourUtc);
            var rect = Chart.DrawRectangle(name, t0, boxL, t1, boxH, Color.FromArgb(40, 212, 175, 55));
            rect.IsFilled = true;
            rect.IsInteractive = false;
            _drawnObjects.Add(name);
        }

        private void RefreshVisuals(DateTime utcNow, bool force)
        {
            if (!EnableChartVisuals || _hudText == null) return;
            if (!force && (utcNow - _lastHudRefreshUtc).TotalSeconds < 1.0) return;
            _lastHudRefreshUtc = utcNow;

            DateTime pragueNow = ShanghaiSqueezeStrategyCore.GetPragueTime(utcNow);
            DateTime vnNow = ShanghaiSqueezeStrategyCore.GetVietnamTime(utcNow);
            string status = _protection.IsChallengeTargetLocked ? "TARGET LOCKED"
                : _protection.IsAnyHalted ? "HALTED"
                : utcNow.Hour >= RolloverBlackoutStartHourUtc ? "ROLLOVER BLACKOUT"
                : (utcNow.Hour >= LondonBlackoutStartHourUtc && utcNow.Hour < LondonBlackoutEndHourUtc) ? "LONDON BLACKOUT"
                : "ACTIVE";

            _hudText.Text = string.Format(
                CultureInfo.InvariantCulture,
                "ShanghaiSqueezeBreakout ({0}) | {1}\n" +
                "UTC: {2:HH:mm} | Prague: {3:HH:mm} | VN: {4:HH:mm}\n" +
                "H1 Bias: {5} (ER={6:F2}) | Trades: {7}/{8}\n" +
                "Daily DD (Prague/VN): -{9:F2}% / -{10:F2}% (Halt -{11:F2}%)\n" +
                "Account Equity: ${12:#,##0.00} ({13:+0.00;-0.00;0.00}%)",
                SymbolName, status, utcNow, pragueNow, vnNow,
                _lastH1BiasText, _lastH1Er, _tradesToday, MaxTradesPerDay,
                _protection.PragueDailyDdPercent, _protection.VnDailyDdPercent, DailyHardLossLimitPercent,
                Account.Equity, StartingAccountBalance > 0.0 ? ((Account.Equity - StartingAccountBalance) / StartingAccountBalance) * 100.0 : 0.0);
        }

        private void ClearVisuals()
        {
            foreach (var n in _drawnObjects) Chart.RemoveObject(n);
            _drawnObjects.Clear();
            if (_hudBorder != null)
            {
                Chart.RemoveControl(_hudBorder);
                _hudBorder = null;
                _hudText = null;
            }
        }

        #endregion
    }

    public static class ShanghaiSqueezeStrategyCore
    {
        public static bool TryResolveTimeFrameDuration(TimeFrame tf, out TimeSpan duration)
        {
            if (tf == TimeFrame.Minute) { duration = TimeSpan.FromMinutes(1); return true; }
            if (tf == TimeFrame.Minute5) { duration = TimeSpan.FromMinutes(5); return true; }
            if (tf == TimeFrame.Minute15) { duration = TimeSpan.FromMinutes(15); return true; }
            if (tf == TimeFrame.Minute30) { duration = TimeSpan.FromMinutes(30); return true; }
            if (tf == TimeFrame.Hour) { duration = TimeSpan.FromHours(1); return true; }
            duration = TimeSpan.Zero;
            return false;
        }

        public static int ResolveLastClosedBarOffset(DateTime latestBarOpenUtc, DateTime serverTimeUtc, TimeSpan barDuration)
        {
            if (barDuration <= TimeSpan.Zero) return 1;
            DateTime openUtc = latestBarOpenUtc.Kind == DateTimeKind.Utc ? latestBarOpenUtc : DateTime.SpecifyKind(latestBarOpenUtc, DateTimeKind.Utc);
            DateTime nowUtc = serverTimeUtc.Kind == DateTimeKind.Utc ? serverTimeUtc : DateTime.SpecifyKind(serverTimeUtc, DateTimeKind.Utc);
            return openUtc + barDuration <= nowUtc ? 0 : 1;
        }

        public static int FindLastClosedHtfIndex(TimeSeries openTimes, int count, DateTime closedBarCloseUtc, TimeSpan htfDuration)
        {
            int lo = 0, hi = count - 1, ans = -1;
            while (lo <= hi)
            {
                int mid = lo + ((hi - lo) / 2);
                DateTime openUtc = openTimes[mid].Kind == DateTimeKind.Utc ? openTimes[mid] : DateTime.SpecifyKind(openTimes[mid], DateTimeKind.Utc);
                if (openUtc + htfDuration <= closedBarCloseUtc) { ans = mid; lo = mid + 1; }
                else hi = mid - 1;
            }
            return ans;
        }

        public static int GetPragueUtcOffsetHours(DateTime utc)
        {
            DateTime u = utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            DateTime marchStart = LastSundayOfMonth(u.Year, 3).AddHours(1);
            DateTime octEnd = LastSundayOfMonth(u.Year, 10).AddHours(1);
            return (u >= marchStart && u < octEnd) ? 2 : 1;
        }

        private static DateTime LastSundayOfMonth(int year, int month)
        {
            int days = DateTime.DaysInMonth(year, month);
            var dt = new DateTime(year, month, days, 0, 0, 0, DateTimeKind.Utc);
            return dt.AddDays(-(int)dt.DayOfWeek);
        }

        public static DateTime GetPragueTime(DateTime utc)
        {
            DateTime u = utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            return u.AddHours(GetPragueUtcOffsetHours(u));
        }

        public static (DateTime TradingDate, DateTime DayStartUtc) GetPragueTradingDayBoundsUtc(DateTime utc)
        {
            DateTime pNow = GetPragueTime(utc);
            DateTime pMidnight = pNow.Date;
            // Convert Prague 00:00 back to UTC cleanly
            DateTime approxUtc = DateTime.SpecifyKind(pMidnight.AddHours(-1), DateTimeKind.Utc);
            int offset = GetPragueUtcOffsetHours(approxUtc.AddHours(1));
            DateTime startUtc = DateTime.SpecifyKind(pMidnight.AddHours(-offset), DateTimeKind.Utc);
            return (pMidnight, startUtc);
        }

        public static DateTime GetVietnamTime(DateTime utc)
        {
            DateTime u = utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            return u.AddHours(7);
        }

        public static (DateTime TradingDate, DateTime DayStartUtc) GetVietnamTradingDayBoundsUtc(DateTime utc)
        {
            DateTime vnDate = GetVietnamTime(utc).Date;
            DateTime startUtc = DateTime.SpecifyKind(vnDate.AddHours(-7), DateTimeKind.Utc);
            return (vnDate, startUtc);
        }

        public static double[] ComputeWilderAtr(IReadOnlyList<BarSnapshot> bars, int period)
        {
            var atr = new double[bars.Count];
            if (bars.Count == 0 || period <= 0) return atr;
            double sum = 0.0;
            for (int i = 0; i < bars.Count; i++)
            {
                double tr = i == 0
                    ? bars[i].High - bars[i].Low
                    : Math.Max(bars[i].High - bars[i].Low,
                        Math.Max(Math.Abs(bars[i].High - bars[i - 1].Close), Math.Abs(bars[i].Low - bars[i - 1].Close)));
                if (i < period)
                {
                    sum += tr;
                    if (i == period - 1) atr[i] = sum / period;
                }
                else
                {
                    atr[i] = ((atr[i - 1] * (period - 1)) + tr) / period;
                }
            }
            return atr;
        }

        public static double[] ComputeEma(IReadOnlyList<BarSnapshot> bars, int period)
        {
            var ema = new double[bars.Count];
            if (bars.Count == 0 || period <= 0) return ema;
            double k = 2.0 / (period + 1.0);
            ema[0] = bars[0].Close;
            for (int i = 1; i < bars.Count; i++)
                ema[i] = ((bars[i].Close - ema[i - 1]) * k) + ema[i - 1];
            return ema;
        }

        public static double ComputeKaufmanEfficiencyRatio(IReadOnlyList<BarSnapshot> bars, int period)
        {
            if (bars == null || period <= 0 || bars.Count <= period) return 0.0;
            int endIdx = bars.Count - 1;
            double net = Math.Abs(bars[endIdx].Close - bars[endIdx - period].Close);
            double vol = 0.0;
            for (int k = endIdx - period + 1; k <= endIdx; k++)
                vol += Math.Abs(bars[k].Close - bars[k - 1].Close);
            return vol > 0.0 ? net / vol : 0.0;
        }

        public static bool TryComputePriorShanghaiBox(
            IReadOnlyList<BarSnapshot> closedM5Bars,
            DateTime currentUtcDate,
            int boxStartHourUtc,
            out double boxHigh,
            out double boxLow)
        {
            boxHigh = double.MinValue;
            boxLow = double.MaxValue;
            DateTime prevDate = currentUtcDate.Date.AddDays(-1);
            int count = 0;
            for (int i = 0; i < closedM5Bars.Count; i++)
            {
                var b = closedM5Bars[i];
                if (b.OpenTimeUtc.Date == prevDate && b.OpenTimeUtc.Hour >= boxStartHourUtc)
                {
                    boxHigh = Math.Max(boxHigh, b.High);
                    boxLow = Math.Min(boxLow, b.Low);
                    count++;
                }
            }
            return count >= 6 && boxHigh > boxLow;
        }

        public static StrategySignal EvaluateShanghaiBoxBreakout(
            IReadOnlyList<BarSnapshot> closedM5Bars,
            DateTime barCloseUtc,
            double boxHigh,
            double boxLow,
            double m15Atr,
            double h1Atr,
            ShanghaiSqueezeParams p)
        {
            if (closedM5Bars.Count < 2 || m15Atr <= 0.0 || h1Atr <= 0.0) return null;
            if (barCloseUtc.Hour < 0 || barCloseUtc.Hour >= p.ShanghaiBoxBreakoutEndHourUtc) return null;
            if ((boxHigh - boxLow) > p.MaxShanghaiBoxH1Atr * h1Atr) return null;

            var bar = closedM5Bars[^1];
            var prev = closedM5Bars[^2];
            double rng = Math.Max(0.01, bar.High - bar.Low);
            if ((bar.Body / rng) < p.ShanghaiBreakoutMinBodyRatio) return null;

            double slDist = Math.Clamp(p.ShanghaiSlM15AtrMult * m15Atr, p.MinSlPrice, p.MaxSlPrice);
            if (bar.IsBullish && bar.Close > boxHigh && prev.Close <= boxHigh)
            {
                return new StrategySignal
                {
                    Engine = EngineKind.ShanghaiBox,
                    Direction = TradeType.Buy,
                    RawStopLossPrice = bar.Close - slDist,
                    TargetRR = p.ShanghaiTargetRR,
                    BreakevenTriggerRR = 0.0,
                    TrailingTriggerRR = 0.0,
                    TrailingM5AtrMult = 0.0,
                    MaxHoldM5Bars = p.ShanghaiMaxHoldM5Bars,
                    Reason = "ShanghaiBox_BullBO"
                };
            }
            if (bar.IsBearish && bar.Close < boxLow && prev.Close >= boxLow)
            {
                return new StrategySignal
                {
                    Engine = EngineKind.ShanghaiBox,
                    Direction = TradeType.Sell,
                    RawStopLossPrice = bar.Close + slDist,
                    TargetRR = p.ShanghaiTargetRR,
                    BreakevenTriggerRR = 0.0,
                    TrailingTriggerRR = 0.0,
                    TrailingM5AtrMult = 0.0,
                    MaxHoldM5Bars = p.ShanghaiMaxHoldM5Bars,
                    Reason = "ShanghaiBox_BearBO"
                };
            }
            return null;
        }

        public static StrategySignal EvaluateM15Squeeze(
            BarSnapshot latestClosedM5,
            IReadOnlyList<BarSnapshot> closedM15Bars,
            IReadOnlyList<BarSnapshot> closedH1Bars,
            double h1FastEma,
            double h1SlowEma,
            DateTime barCloseUtc,
            double m15Atr,
            ShanghaiSqueezeParams p)
        {
            int hr = barCloseUtc.Hour;
            if (hr >= p.RolloverBlackoutStartHourUtc) return null;
            if (hr >= p.LondonBlackoutStartHourUtc && hr < p.LondonBlackoutEndHourUtc) return null;
            if (closedM15Bars.Count < p.SqueezeLookbackBarsM15 + 2 || closedH1Bars.Count == 0 || m15Atr <= 0.0) return null;

            int endIdx = closedM15Bars.Count - 1;
            double sqH = double.MinValue, sqL = double.MaxValue;
            for (int k = endIdx - p.SqueezeLookbackBarsM15; k < endIdx; k++)
            {
                sqH = Math.Max(sqH, closedM15Bars[k].High);
                sqL = Math.Min(sqL, closedM15Bars[k].Low);
            }
            if ((sqH - sqL) > p.MaxSqueezeRangeM15Atr * m15Atr) return null;

            var c = closedM15Bars[endIdx];
            double rng = Math.Max(0.01, c.High - c.Low);
            if (c.Body < p.MinSqueezeExpansionBodyM15Atr * m15Atr || (c.Body / rng) < p.MinSqueezeExpansionBodyRatio)
                return null;

            double h1Close = closedH1Bars[^1].Close;
            bool h1Up = h1Close > h1FastEma && h1FastEma > h1SlowEma;
            bool h1Dn = h1Close < h1FastEma && h1FastEma < h1SlowEma;
            double slDist = Math.Clamp(p.SqueezeSlM15AtrMult * m15Atr, p.MinSlPrice, p.MaxSlPrice);

            if (c.Close > sqH && h1Up)
            {
                return new StrategySignal
                {
                    Engine = EngineKind.M15Squeeze,
                    Direction = TradeType.Buy,
                    RawStopLossPrice = latestClosedM5.Close - slDist,
                    TargetRR = p.SqueezeTargetRR,
                    BreakevenTriggerRR = p.SqueezeBreakevenTriggerRR,
                    TrailingTriggerRR = p.SqueezeTrailingTriggerRR,
                    TrailingM5AtrMult = p.SqueezeTrailingM5AtrMult,
                    MaxHoldM5Bars = p.SqueezeMaxHoldM5Bars,
                    Reason = "M15Squeeze_BullExp"
                };
            }
            if (c.Close < sqL && h1Dn)
            {
                return new StrategySignal
                {
                    Engine = EngineKind.M15Squeeze,
                    Direction = TradeType.Sell,
                    RawStopLossPrice = latestClosedM5.Close + slDist,
                    TargetRR = p.SqueezeTargetRR,
                    BreakevenTriggerRR = p.SqueezeBreakevenTriggerRR,
                    TrailingTriggerRR = p.SqueezeTrailingTriggerRR,
                    TrailingM5AtrMult = p.SqueezeTrailingM5AtrMult,
                    MaxHoldM5Bars = p.SqueezeMaxHoldM5Bars,
                    Reason = "M15Squeeze_BearExp"
                };
            }
            return null;
        }

        public static bool PassesSpreadGate(double ask, double bid, double m5Atr, double maxSpreadAtr, double maxAbsSpread, out double spread)
        {
            spread = Math.Max(0.0, ask - bid);
            if (maxAbsSpread > 0.0 && spread > maxAbsSpread) return false;
            if (maxSpreadAtr > 0.0 && m5Atr > 0.0 && spread > maxSpreadAtr * m5Atr) return false;
            return true;
        }

        public static double ComputeEffectiveRiskPercent(
            double currentEquity,
            double peakEquity,
            double pragueDayPnlDollars,
            double dailyUsedPct,
            double openPortfolioRiskPct,
            ShanghaiSqueezeParams p)
        {
            double riskPct = p.RiskPercent;
            if (p.EnableProfitCushionScaling && p.StartingAccountBalance > 0.0)
            {
                double cushionPct = ((currentEquity - p.StartingAccountBalance) / p.StartingAccountBalance) * 100.0;
                if (cushionPct >= p.ProfitCushionThresholdPercent && pragueDayPnlDollars >= 0.0)
                    riskPct = p.CushionRiskPercent;
            }

            if (p.EnableSurvivalDrawdownThrottle && p.StartingAccountBalance > 0.0)
            {
                double overallDdPct = ((p.StartingAccountBalance - currentEquity) / p.StartingAccountBalance) * 100.0;
                if (overallDdPct >= p.OverallDdTier3Percent)
                    riskPct *= p.OverallDdTier3Factor;
                else if (overallDdPct >= p.OverallDdTier2Percent)
                    riskPct *= p.OverallDdTier2Factor;
                else if (overallDdPct >= p.OverallDdTier1Percent)
                    riskPct *= p.OverallDdTier1Factor;
                else if (peakEquity > 0.0)
                {
                    double pttPct = ((peakEquity - currentEquity) / peakEquity) * 100.0;
                    if (pttPct >= p.PeakDdThrottlePercent)
                        riskPct *= p.PeakDdThrottleFactor;
                }
            }

            double remBudget = p.DailyBudgetCapPercent - Math.Max(0.0, dailyUsedPct) - Math.Max(0.0, openPortfolioRiskPct);
            if (remBudget < 0.10) return 0.0;
            return Math.Min(riskPct, remBudget);
        }

        public static OrderSizingResult CalculateOrderSizing(
            TradeType direction,
            double entryPrice,
            double rawSlPrice,
            double targetRR,
            double minSlPrice,
            double maxSlPrice,
            double equity,
            double riskPercent,
            double pipSize,
            double pipValue,
            double tickSize,
            double volumeMin,
            double volumeMax,
            double volumeStep,
            double freeMargin,
            Func<double, double> normalizeVolumeDown,
            Func<TradeType, double, double> estimateMargin,
            EngineKind engine,
            int maxHoldM5Bars)
        {
            double rawDist = Math.Abs(entryPrice - rawSlPrice);
            if ((direction == TradeType.Buy && rawSlPrice >= entryPrice) || (direction == TradeType.Sell && rawSlPrice <= entryPrice))
                return new OrderSizingResult { IsValid = false, RejectionReason = "Invalid SL side" };

            double slDist = Math.Clamp(rawDist, minSlPrice, maxSlPrice);
            double tick = tickSize > 0.0 ? tickSize : 0.01;
            double slPrice = direction == TradeType.Buy ? entryPrice - slDist : entryPrice + slDist;
            slPrice = Math.Round(slPrice / tick, MidpointRounding.AwayFromZero) * tick;
            slDist = Math.Abs(entryPrice - slPrice);

            double tpPrice = direction == TradeType.Buy ? entryPrice + targetRR * slDist : entryPrice - targetRR * slDist;
            tpPrice = Math.Round(tpPrice / tick, MidpointRounding.AwayFromZero) * tick;

            double pSize = pipSize > 0.0 ? pipSize : 1.0;
            double pVal = pipValue > 0.0 ? pipValue : 1.0;
            double riskDollars = equity * (riskPercent / 100.0);
            double slPips = slDist / pSize;
            double tpPips = Math.Abs(tpPrice - entryPrice) / pSize;

            double rawVol = slPips > 0.0 ? riskDollars / (slPips * pVal) : 0.0;
            double vol = normalizeVolumeDown(Math.Min(volumeMax, rawVol));

            double marginCap = freeMargin * 0.85;
            while (vol >= volumeMin && estimateMargin(direction, vol) > marginCap)
                vol = normalizeVolumeDown(vol - volumeStep);

            if (vol < volumeMin)
                return new OrderSizingResult { IsValid = false, RejectionReason = "Volume below minimum or insufficient margin" };

            return new OrderSizingResult
            {
                IsValid = true,
                VolumeInUnits = vol,
                StopLossPrice = slPrice,
                TakeProfitPrice = tpPrice,
                SlDistancePrice = slDist,
                SlPips = slPips,
                TpPips = tpPips,
                EffectiveRiskPercent = riskPercent,
                Comment = string.Format(CultureInfo.InvariantCulture, "SSQ|{0}|{1:F2}|{2}", (int)engine, slDist, maxHoldM5Bars)
            };
        }

        public static bool TryParseCommentMetadata(string comment, out EngineKind engine, out double initialRiskPrice, out int maxHoldM5Bars)
        {
            engine = EngineKind.None;
            initialRiskPrice = 0.0;
            maxHoldM5Bars = 0;
            if (string.IsNullOrWhiteSpace(comment)) return false;
            var parts = comment.Split('|');
            if (parts.Length < 4 || !string.Equals(parts[0], "SSQ", StringComparison.Ordinal)) return false;
            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int eInt)) return false;
            if (!double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out initialRiskPrice)) return false;
            if (!int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out maxHoldM5Bars)) return false;
            engine = (EngineKind)eInt;
            return true;
        }

        public static double FloorToStep(double value, double step)
        {
            if (step <= 0.0) return value;
            return Math.Floor((value + 1e-9) / step) * step;
        }
    }
}
