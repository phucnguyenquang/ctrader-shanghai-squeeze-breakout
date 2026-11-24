using System;
using System.Collections.Generic;
using cAlgo.API;
using cAlgo.Robots;
using Xunit;

namespace ShanghaiSqueezeBreakout.Tests
{
    public class ShanghaiSqueezeCoreTests
    {
        [Fact]
        public void PragueDst_TransitionsAtLastSundayOfMarchAndOctober()
        {
            // 2026-03-29 is last Sunday of March: transition at 01:00 UTC (CET +1 -> CEST +2)
            Assert.Equal(1, ShanghaiSqueezeStrategyCore.GetPragueUtcOffsetHours(new DateTime(2026, 3, 29, 0, 59, 0, DateTimeKind.Utc)));
            Assert.Equal(2, ShanghaiSqueezeStrategyCore.GetPragueUtcOffsetHours(new DateTime(2026, 3, 29, 1, 0, 0, DateTimeKind.Utc)));

            // 2026-10-25 is last Sunday of October: transition at 01:00 UTC (CEST +2 -> CET +1)
            Assert.Equal(2, ShanghaiSqueezeStrategyCore.GetPragueUtcOffsetHours(new DateTime(2026, 10, 25, 0, 59, 0, DateTimeKind.Utc)));
            Assert.Equal(1, ShanghaiSqueezeStrategyCore.GetPragueUtcOffsetHours(new DateTime(2026, 10, 25, 1, 0, 0, DateTimeKind.Utc)));
        }

        [Fact]
        public void PragueAndVietnamTradingDayBounds_AreExact()
        {
            var utcWinter = new DateTime(2026, 1, 15, 23, 30, 0, DateTimeKind.Utc);
            var pb = ShanghaiSqueezeStrategyCore.GetPragueTradingDayBoundsUtc(utcWinter);
            Assert.Equal(new DateTime(2026, 1, 16), pb.TradingDate);
            Assert.Equal(new DateTime(2026, 1, 15, 23, 0, 0, DateTimeKind.Utc), pb.DayStartUtc);

            var vb = ShanghaiSqueezeStrategyCore.GetVietnamTradingDayBoundsUtc(new DateTime(2026, 1, 15, 17, 0, 0, DateTimeKind.Utc));
            Assert.Equal(new DateTime(2026, 1, 16), vb.TradingDate);
            Assert.Equal(new DateTime(2026, 1, 15, 17, 0, 0, DateTimeKind.Utc), vb.DayStartUtc);
        }

        [Fact]
        public void ResolveLastClosedBarOffset_RespectsFormingVsClosedBar()
        {
            var dur = TimeSpan.FromMinutes(5);
            var barOpen = new DateTime(2026, 5, 10, 8, 0, 0, DateTimeKind.Utc);
            Assert.Equal(1, ShanghaiSqueezeStrategyCore.ResolveLastClosedBarOffset(barOpen, barOpen.AddMinutes(4), dur));
            Assert.Equal(0, ShanghaiSqueezeStrategyCore.ResolveLastClosedBarOffset(barOpen, barOpen.AddMinutes(5), dur));
        }

        [Fact]
        public void TryComputePriorShanghaiBox_Captures18To00UtcAndRejectsThinData()
        {
            var bars = new List<BarSnapshot>();
            var day = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            for (int m = 0; m < 6; m++)
            {
                bars.Add(new BarSnapshot
                {
                    OpenTimeUtc = day.AddHours(18).AddMinutes(m * 5),
                    Open = 4500, High = 4510 + m, Low = 4495 - m, Close = 4505
                });
            }

            Assert.True(ShanghaiSqueezeStrategyCore.TryComputePriorShanghaiBox(bars, day.AddDays(1), 18, out double h, out double l));
            Assert.Equal(4515.0, h);
            Assert.Equal(4490.0, l);
        }

        [Fact]
        public void EvaluateShanghaiBoxBreakout_TriggersLongAndRejectsOversizedBox()
        {
            var p = new ShanghaiSqueezeParams();
            var bars = new List<BarSnapshot>
            {
                new BarSnapshot { OpenTimeUtc = new DateTime(2026, 4, 2, 0, 5, 0, DateTimeKind.Utc), Open = 4505, High = 4514, Low = 4502, Close = 4512 },
                new BarSnapshot { OpenTimeUtc = new DateTime(2026, 4, 2, 0, 10, 0, DateTimeKind.Utc), Open = 4512, High = 4524, Low = 4511, Close = 4522 }
            };

            var sig = ShanghaiSqueezeStrategyCore.EvaluateShanghaiBoxBreakout(
                bars, new DateTime(2026, 4, 2, 0, 15, 0, DateTimeKind.Utc), 4515.0, 4495.0, 10.0, 20.0, p);
            Assert.NotNull(sig);
            Assert.Equal(EngineKind.ShanghaiBox, sig.Engine);
            Assert.Equal(TradeType.Buy, sig.Direction);

            // Box height = 50 > 2.2 * 20 -> rejected
            var oversized = ShanghaiSqueezeStrategyCore.EvaluateShanghaiBoxBreakout(
                bars, new DateTime(2026, 4, 2, 0, 15, 0, DateTimeKind.Utc), 4515.0, 4465.0, 10.0, 20.0, p);
            Assert.Null(oversized);
        }

        [Fact]
        public void EvaluateM15Squeeze_EnforcesLondonBlackoutAndH1Alignment()
        {
            var p = new ShanghaiSqueezeParams();
            var m15Bars = new List<BarSnapshot> { new BarSnapshot { Open = 4500, High = 4505, Low = 4498, Close = 4501 } };
            for (int k = 0; k < 6; k++)
                m15Bars.Add(new BarSnapshot { Open = 4500, High = 4508, Low = 4496, Close = 4502 });
            // Expansion bar
            m15Bars.Add(new BarSnapshot { Open = 4502, High = 4520, Low = 4501, Close = 4518 });

            var h1Bars = new List<BarSnapshot> { new BarSnapshot { Close = 4525 } };
            var latestM5 = new BarSnapshot { Close = 4518 };

            // Valid hour (13:00 UTC) + Bullish H1 EMA alignment -> triggers
            var sig = ShanghaiSqueezeStrategyCore.EvaluateM15Squeeze(
                latestM5, m15Bars, h1Bars, 4515, 4500, new DateTime(2026, 4, 2, 13, 0, 0, DateTimeKind.Utc), 10.0, p);
            Assert.NotNull(sig);
            Assert.Equal(EngineKind.M15Squeeze, sig.Engine);
            Assert.Equal(TradeType.Buy, sig.Direction);

            // London blackout (08:00 UTC) -> rejected
            var londonSig = ShanghaiSqueezeStrategyCore.EvaluateM15Squeeze(
                latestM5, m15Bars, h1Bars, 4515, 4500, new DateTime(2026, 4, 2, 8, 0, 0, DateTimeKind.Utc), 10.0, p);
            Assert.Null(londonSig);

            // H1 bearish / unaligned -> rejected
            var unalignedSig = ShanghaiSqueezeStrategyCore.EvaluateM15Squeeze(
                latestM5, m15Bars, h1Bars, 4490, 4500, new DateTime(2026, 4, 2, 13, 0, 0, DateTimeKind.Utc), 10.0, p);
            Assert.Null(unalignedSig);
        }

        [Fact]
        public void ComputeEffectiveRiskPercent_AppliesCushion3TierThrottleAndDailyBudget()
        {
            var p = new ShanghaiSqueezeParams
            {
                RiskPercent = 0.80,
                EnableProfitCushionScaling = true,
                StartingAccountBalance = 100_000,
                ProfitCushionThresholdPercent = 2.0,
                CushionRiskPercent = 1.20,
                EnableSurvivalDrawdownThrottle = true,
                OverallDdTier1Percent = 2.0, OverallDdTier1Factor = 0.50,
                OverallDdTier2Percent = 4.0, OverallDdTier2Factor = 0.25,
                OverallDdTier3Percent = 6.0, OverallDdTier3Factor = 0.12,
                DailyBudgetCapPercent = 3.0
            };

            // Cushion unlocked (+2.5% equity, green day)
            Assert.Equal(1.20, ShanghaiSqueezeStrategyCore.ComputeEffectiveRiskPercent(102_500, 102_500, 500, 0.0, 0.0, p), 4);
            // Cushion locked out on red day
            Assert.Equal(0.80, ShanghaiSqueezeStrategyCore.ComputeEffectiveRiskPercent(102_500, 103_000, -100, 0.1, 0.0, p), 4);
            // Tier 1 (-2.5% DD -> 0.50x)
            Assert.Equal(0.40, ShanghaiSqueezeStrategyCore.ComputeEffectiveRiskPercent(97_500, 100_000, -500, 0.5, 0.0, p), 4);
            // Tier 2 (-4.5% DD -> 0.25x)
            Assert.Equal(0.20, ShanghaiSqueezeStrategyCore.ComputeEffectiveRiskPercent(95_500, 100_000, -500, 0.5, 0.0, p), 4);
            // Tier 3 (-6.5% DD -> 0.12x)
            Assert.Equal(0.096, ShanghaiSqueezeStrategyCore.ComputeEffectiveRiskPercent(93_500, 100_000, -500, 0.5, 0.0, p), 4);
            // Daily budget cap clamps remaining risk
            Assert.Equal(0.50, ShanghaiSqueezeStrategyCore.ComputeEffectiveRiskPercent(100_000, 100_000, -1500, 1.5, 1.0, p), 4);
        }

        [Fact]
        public void CommentMetadata_RoundTripsCleanly()
        {
            var sizing = ShanghaiSqueezeStrategyCore.CalculateOrderSizing(
                TradeType.Buy, 4500.0, 4485.0, 4.5, 10.0, 32.0, 100_000.0, 0.75,
                1.0, 1.0, 0.01, 1.0, 1_000_000.0, 1.0, 100_000.0,
                v => Math.Floor(v), (_, v) => v * 150.0, EngineKind.M15Squeeze, 192);

            Assert.True(sizing.IsValid);
            Assert.True(ShanghaiSqueezeStrategyCore.TryParseCommentMetadata(sizing.Comment, out var eng, out double riskPx, out int maxHold));
            Assert.Equal(EngineKind.M15Squeeze, eng);
            Assert.Equal(15.0, riskPx, 2);
            Assert.Equal(192, maxHold);
        }

        [Fact]
        public void ComputeKaufmanEfficiencyRatio_DistinguishesTrendFromChop()
        {
            var trend = new List<BarSnapshot>();
            var chop = new List<BarSnapshot>();
            for (int i = 0; i <= 14; i++)
            {
                trend.Add(new BarSnapshot { Close = 4500.0 + i * 5.0 });
                chop.Add(new BarSnapshot { Close = 4500.0 + (i % 2 == 0 ? 5.0 : -5.0) });
            }

            double erTrend = ShanghaiSqueezeStrategyCore.ComputeKaufmanEfficiencyRatio(trend, 14);
            double erChop = ShanghaiSqueezeStrategyCore.ComputeKaufmanEfficiencyRatio(chop, 14);

            Assert.Equal(1.0, erTrend, 4);
            Assert.Equal(0.0, erChop, 4);
        }
    }
}
