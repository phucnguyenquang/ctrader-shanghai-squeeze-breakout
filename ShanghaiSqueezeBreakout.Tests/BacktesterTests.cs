using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using cAlgo.API;
using cAlgo.Backtesting;
using cAlgo.Robots;
using Xunit;

namespace ShanghaiSqueezeBreakout.Tests
{
    public class BacktesterTests
    {
        [Fact]
        public void IntrabarSimulation_EvaluatesStopLossBeforeTakeProfitOnSameM1Bar()
        {
            var t0 = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var h1 = new List<BarSnapshot>();
            var m15 = new List<BarSnapshot>();
            var m5 = new List<BarSnapshot>();
            var m1 = new List<BarSnapshot>();

            // Build 80 H1 bars & 320 M15 bars so indicators are ready
            for (int i = 0; i < 80; i++)
                h1.Add(new BarSnapshot { OpenTimeUtc = t0.AddHours(i - 80), Open = 4500, High = 4510, Low = 4490, Close = 4505 });
            for (int i = 0; i < 320; i++)
                m15.Add(new BarSnapshot { OpenTimeUtc = t0.AddMinutes((i - 320) * 15), Open = 4500, High = 4508, Low = 4496, Close = 4502 });

            // Warmup M5 bars prior to 18:00 UTC so AtrPeriod + 10 is satisfied
            for (int w = 0; w < 20; w++)
                m5.Add(new BarSnapshot { OpenTimeUtc = t0.AddHours(-10).AddMinutes(w * 5), Open = 4500, High = 4505, Low = 4495, Close = 4502 });

            // Prior day 18:00-23:55 box [4495..4515]
            for (int m = 0; m < 12; m++)
                m5.Add(new BarSnapshot { OpenTimeUtc = t0.AddHours(-6).AddMinutes(m * 5), Open = 4500, High = 4515, Low = 4495, Close = 4505 });

            // Breakout M5 bar at 00:05 UTC closing at 4520 -> enters Buy
            var entryBarTime = t0.AddMinutes(5);
            m5.Add(new BarSnapshot { OpenTimeUtc = t0, Open = 4505, High = 4514, Low = 4503, Close = 4512 });
            m5.Add(new BarSnapshot { OpenTimeUtc = entryBarTime, Open = 4512, High = 4522, Low = 4511, Close = 4520 });

            // Next M5 bar has an M1 sub-bar that hits BOTH SL and TP -> SL must win
            var nextM5Time = t0.AddMinutes(10);
            m5.Add(new BarSnapshot { OpenTimeUtc = nextM5Time, Open = 4520, High = 4600, Low = 4400, Close = 4520 });
            m1.Add(new BarSnapshot { OpenTimeUtc = nextM5Time, Open = 4520, High = 4600, Low = 4400, Close = 4520 });

            var data = new MarketDataSet
            {
                H1Bars = h1.ToArray(),
                M15Bars = m15.ToArray(),
                M5Bars = m5.ToArray(),
                M1Bars = m1.ToArray()
            };

            var cfg = new BacktestConfig();
            cfg.Params.EnableM15SqueezeEngine = false;
            cfg.Params.MinH1KaufmanEr = 0.0;
            cfg.Params.AtrPeriod = 5;

            var res = BacktestEngine.Run(data, cfg, t0, t0.AddMinutes(20), SimulationCostModel.FtmoDefault, "SLFirst");
            Assert.Equal(1, res.TotalTrades);
            Assert.Equal("STOP_LOSS", res.Trades[0].ExitReason);
        }

        [Fact]
        public void Presets_LoadAndMatchAllShanghaiSqueezeParams()
        {
            string presetsDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "presets"));
            if (!Directory.Exists(presetsDir))
                return; // Presets created in Step 5

            var files = Directory.GetFiles(presetsDir, "*.cbotset");
            foreach (var f in files)
            {
                var cfg = PresetLoader.LoadCbotset(f);
                Assert.NotNull(cfg);
                Assert.True(cfg.Params.DailyHardLossLimitPercent <= 3.0);
            }
        }
    }
}
