using System;
using System.Collections.Generic;
using cAlgo.API;
using cAlgo.Robots;

namespace cAlgo.Backtesting
{
    public sealed class BacktestConfig
    {
        public string PrimaryTimeFrame { get; set; } = "m5";
        public ShanghaiSqueezeParams Params { get; set; } = new ShanghaiSqueezeParams();

        public BacktestConfig Clone() => new BacktestConfig
        {
            PrimaryTimeFrame = PrimaryTimeFrame,
            Params = Params != null ? Params.Clone() : new ShanghaiSqueezeParams()
        };
    }

    public sealed class SimulationCostModel
    {
        public double StartingBalance { get; set; } = 100_000.0;
        public double FixedSpreadPrice { get; set; } = 0.43;
        public double AdverseSlippagePrice { get; set; } = 0.0;
        public double CommissionPercentPerSide { get; set; } = 0.003;
        public double PipSize { get; set; } = 1.0;
        public double PipValue { get; set; } = 1.0;
        public double TickSize { get; set; } = 0.01;
        public int Digits { get; set; } = 2;
        public double VolumeMin { get; set; } = 1.0;
        public double VolumeMax { get; set; } = 10_000_000.0;
        public double VolumeStep { get; set; } = 1.0;
        public double Leverage { get; set; } = 30.0;

        public static SimulationCostModel FtmoDefault => new SimulationCostModel();

        public static SimulationCostModel FtmoStress => new SimulationCostModel
        {
            FixedSpreadPrice = 0.65,
            AdverseSlippagePrice = 0.25,
            CommissionPercentPerSide = 0.003,
            Leverage = 30.0
        };
    }

    public sealed class MarketDataSet
    {
        public BarSnapshot[] H1Bars { get; set; } = Array.Empty<BarSnapshot>();
        public BarSnapshot[] M15Bars { get; set; } = Array.Empty<BarSnapshot>();
        public BarSnapshot[] M5Bars { get; set; } = Array.Empty<BarSnapshot>();
        public BarSnapshot[] M1Bars { get; set; } = Array.Empty<BarSnapshot>();
    }

    public sealed class TradeRecord
    {
        public int PositionId { get; set; }
        public EngineKind Engine { get; set; }
        public TradeType Direction { get; set; }
        public DateTime EntryTimeUtc { get; set; }
        public DateTime CloseTimeUtc { get; set; }
        public double EntryPrice { get; set; }
        public double ExitPrice { get; set; }
        public double InitialStopLoss { get; set; }
        public double TakeProfitPrice { get; set; }
        public double InitialRiskPrice { get; set; }
        public double InitialVolume { get; set; }
        public double NetProfit { get; set; }
        public double RealizedR { get; set; }
        public bool BreakevenMoved { get; set; }
        public string ExitReason { get; set; }
    }

    public sealed class BacktestResult
    {
        public string Label { get; set; }
        public DateTime StartUtc { get; set; }
        public DateTime EndUtc { get; set; }
        public double StartingBalance { get; set; }
        public double EndingEquity { get; set; }
        public double NetProfit { get; set; }
        public double RoiPercent { get; set; }
        public int TotalTrades { get; set; }
        public int WinningTrades { get; set; }
        public double WinRatePercent { get; set; }
        public double ProfitFactor { get; set; }
        public double TotalNetR { get; set; }
        public double ExpectancyR { get; set; }
        public int TradingDaysCount { get; set; }
        public double MaxDailyDdPraguePercent { get; set; }
        public double MaxDailyDdVnPercent { get; set; }
        public double MaxOverallLossFromStartPercent { get; set; }
        public double MaxPeakToTroughEquityDrawdownPercent { get; set; }
        public int FtmoDailyBreach { get; set; }
        public int FtmoOverallBreach { get; set; }
        public List<TradeRecord> Trades { get; set; } = new List<TradeRecord>();
    }

    public sealed class RollingTrialSummary
    {
        public string Label { get; set; }
        public int TotalWindows { get; set; }
        public int Step1PassCount { get; set; }
        public double Step1PassPercent { get; set; }
        public int Step1MedianDays { get; set; }
        public int Step2PassCount { get; set; }
        public double Step2PassPercent { get; set; }
        public int DailyBreaches { get; set; }
        public int OverallBreaches { get; set; }
        public double WorstDailyDdPraguePercent { get; set; }
        public double WorstDailyDdVnPercent { get; set; }
        public double WorstOverallDdPercent { get; set; }
    }
}
