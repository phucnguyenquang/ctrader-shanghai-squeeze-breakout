using System;
using System.Collections.Generic;
using System.Globalization;
using cAlgo.API;
using cAlgo.Robots;

namespace cAlgo.Backtesting
{
    public sealed class PreparedMarketCache
    {
        public MarketDataSet Data { get; }
        public double[] M5Atr { get; }
        public double[] M15Atr { get; }
        public double[] H1Atr { get; }
        public double[] H1FastEma { get; }
        public double[] H1SlowEma { get; }
        public (int Start, int Count)[] M5ToM1 { get; }
        public int[] M5ToClosedM15 { get; }
        public int[] M5ToClosedH1 { get; }

        public PreparedMarketCache(MarketDataSet data, int atrPeriod, int h1FastEma, int h1SlowEma)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            M5Atr = ShanghaiSqueezeStrategyCore.ComputeWilderAtr(data.M5Bars, atrPeriod);
            M15Atr = ShanghaiSqueezeStrategyCore.ComputeWilderAtr(data.M15Bars, atrPeriod);
            H1Atr = ShanghaiSqueezeStrategyCore.ComputeWilderAtr(data.H1Bars, atrPeriod);
            H1FastEma = ShanghaiSqueezeStrategyCore.ComputeEma(data.H1Bars, h1FastEma);
            H1SlowEma = ShanghaiSqueezeStrategyCore.ComputeEma(data.H1Bars, h1SlowEma);

            var m5 = data.M5Bars;
            var m1 = data.M1Bars;
            var m15 = data.M15Bars;
            var h1 = data.H1Bars;
            var m5Dur = TimeSpan.FromMinutes(5);
            var m15Dur = TimeSpan.FromMinutes(15);
            var h1Dur = TimeSpan.FromHours(1);

            M5ToM1 = new (int Start, int Count)[m5.Length];
            M5ToClosedM15 = new int[m5.Length];
            M5ToClosedH1 = new int[m5.Length];

            int m1Idx = 0, m15Cur = -1, h1Cur = -1;
            for (int i = 0; i < m5.Length; i++)
            {
                DateTime bo = m5[i].OpenTimeUtc;
                DateTime bc = bo + m5Dur;
                while (m1Idx < m1.Length && m1[m1Idx].OpenTimeUtc < bo) m1Idx++;
                int start = m1Idx;
                while (m1Idx < m1.Length && m1[m1Idx].OpenTimeUtc < bc) m1Idx++;
                M5ToM1[i] = (start, m1Idx - start);

                while (m15Cur + 1 < m15.Length && m15[m15Cur + 1].OpenTimeUtc + m15Dur <= bc) m15Cur++;
                M5ToClosedM15[i] = m15Cur;

                while (h1Cur + 1 < h1.Length && h1[h1Cur + 1].OpenTimeUtc + h1Dur <= bc) h1Cur++;
                M5ToClosedH1[i] = h1Cur;
            }
        }
    }

    public static class BacktestEngine
    {
        private sealed class SimPos
        {
            public int PositionId;
            public EngineKind Engine;
            public TradeType Direction;
            public DateTime EntryTimeUtc;
            public int EntryClosedBarCounter;
            public double EntryPrice;
            public double InitialStopLoss;
            public double CurrentStopLoss;
            public double TakeProfitPrice;
            public double InitialRiskPrice;
            public double Volume;
            public double EntryCommission;
            public double BreakevenTriggerRR;
            public double TrailingTriggerRR;
            public double TrailingM5AtrMult;
            public int MaxHoldM5Bars;
            public bool BreakevenMoved;
            public double MaxFavorableR;
        }

        public static BacktestResult Run(
            MarketDataSet data,
            BacktestConfig config,
            DateTime startUtc,
            DateTime endUtc,
            SimulationCostModel costModel = null,
            string label = "Run",
            PreparedMarketCache cache = null,
            double? stopAtEquity = null,
            int minTradingDaysForStop = 0)
        {
            var p = config?.Params ?? new ShanghaiSqueezeParams();
            var costs = costModel ?? SimulationCostModel.FtmoDefault;
            cache ??= new PreparedMarketCache(data, p.AtrPeriod, p.H1FastEmaPeriod, p.H1SlowEmaPeriod);

            DateTime simStart = DateTime.SpecifyKind(startUtc, DateTimeKind.Utc);
            DateTime simEnd = DateTime.SpecifyKind(endUtc, DateTimeKind.Utc);

            var m5 = data.M5Bars;
            var m15 = data.M15Bars;
            var h1 = data.H1Bars;
            var m1 = data.M1Bars;
            var m5Dur = TimeSpan.FromMinutes(5);
            var m1Dur = TimeSpan.FromMinutes(1);

            double balance = costs.StartingBalance;
            double peakEquity = costs.StartingBalance;
            double maxOverallLossPct = 0.0;
            double maxPttDdPct = 0.0;
            double maxDailyDdPraguePct = 0.0;
            double maxDailyDdVnPct = 0.0;

            var pInit = ShanghaiSqueezeStrategyCore.GetPragueTradingDayBoundsUtc(simStart);
            var vInit = ShanghaiSqueezeStrategyCore.GetVietnamTradingDayBoundsUtc(simStart);
            DateTime curPragueDate = pInit.TradingDate;
            DateTime curVnDate = vInit.TradingDate;
            double pragueDayStartEq = balance;
            double vnDayStartEq = balance;
            bool pragueHalted = false;
            bool vnHalted = false;
            bool dailyProfitLocked = false;
            bool challengeTargetLocked = false;
            int tradesToday = 0;
            int consecLossesToday = 0;

            var activeTradingDays = new HashSet<DateTime>();
            var openPositions = new List<SimPos>();
            var trades = new List<TradeRecord>();

            int closedBarCounter = 0;
            int lastShanghaiTradeBar = -9999;
            int lastSqueezeTradeBar = -9999;
            int lastAnyTradeBar = -9999;
            int lastProcessedM15 = -1;
            int nextPosId = 1;

            int firstBar = Array.FindIndex(m5, b => b.OpenTimeUtc >= simStart);
            if (firstBar < 0) firstBar = m5.Length;

            double lastBid = firstBar < m5.Length ? m5[firstBar].Close : (m5.Length > 0 ? m5[0].Close : 0.0);
            double lastAsk = lastBid + costs.FixedSpreadPrice;

            double ComputeFloating()
            {
                double fl = 0.0;
                for (int k = 0; k < openPositions.Count; k++)
                {
                    var pos = openPositions[k];
                    double px = pos.Direction == TradeType.Buy ? lastBid : lastAsk;
                    double diff = pos.Direction == TradeType.Buy ? px - pos.EntryPrice : pos.EntryPrice - px;
                    fl += (diff / costs.PipSize) * costs.PipValue * pos.Volume - pos.EntryCommission;
                }
                return fl;
            }

            double ComputeEquity() => balance + ComputeFloating();

            void CheckDayRollover(DateTime utc)
            {
                var pb = ShanghaiSqueezeStrategyCore.GetPragueTradingDayBoundsUtc(utc);
                if (pb.TradingDate > curPragueDate)
                {
                    curPragueDate = pb.TradingDate;
                    pragueDayStartEq = ComputeEquity();
                    pragueHalted = false;
                    dailyProfitLocked = false;
                    tradesToday = 0;
                    consecLossesToday = 0;
                }
                var vb = ShanghaiSqueezeStrategyCore.GetVietnamTradingDayBoundsUtc(utc);
                if (vb.TradingDate > curVnDate)
                {
                    curVnDate = vb.TradingDate;
                    vnDayStartEq = ComputeEquity();
                    vnHalted = false;
                }
            }

            void ClosePos(SimPos pos, DateTime closeUtc, double fillPx, string reason)
            {
                double diff = pos.Direction == TradeType.Buy ? fillPx - pos.EntryPrice : pos.EntryPrice - fillPx;
                double gross = (diff / costs.PipSize) * costs.PipValue * pos.Volume;
                double exitComm = pos.Volume * fillPx * (costs.CommissionPercentPerSide / 100.0);
                balance += gross - exitComm;
                double totalComm = pos.EntryCommission + exitComm;
                double net = gross - totalComm;
                double denom = pos.InitialRiskPrice * pos.Volume * (costs.PipValue / costs.PipSize);
                double realizedR = denom > 0.0 ? net / denom : 0.0;
                if (net < 0.0) consecLossesToday++;
                else if (net > 0.0) consecLossesToday = 0;

                trades.Add(new TradeRecord
                {
                    PositionId = pos.PositionId,
                    Engine = pos.Engine,
                    Direction = pos.Direction,
                    EntryTimeUtc = pos.EntryTimeUtc,
                    CloseTimeUtc = closeUtc,
                    EntryPrice = pos.EntryPrice,
                    ExitPrice = fillPx,
                    InitialStopLoss = pos.InitialStopLoss,
                    TakeProfitPrice = pos.TakeProfitPrice,
                    InitialRiskPrice = pos.InitialRiskPrice,
                    InitialVolume = pos.Volume,
                    NetProfit = net,
                    RealizedR = realizedR,
                    BreakevenMoved = pos.BreakevenMoved,
                    ExitReason = reason
                });
                openPositions.Remove(pos);
            }

            void CloseAll(DateTime closeUtc, string reason)
            {
                for (int k = openPositions.Count - 1; k >= 0; k--)
                {
                    var pos = openPositions[k];
                    double px = pos.Direction == TradeType.Buy ? lastBid - costs.AdverseSlippagePrice : lastAsk + costs.AdverseSlippagePrice;
                    ClosePos(pos, closeUtc, px, reason);
                }
            }

            void UpdateProtection(DateTime utc)
            {
                double eq = ComputeEquity();
                if (eq > peakEquity) peakEquity = eq;

                if (pragueDayStartEq > 0.0)
                {
                    double ddP = Math.Max(((pragueDayStartEq - eq) / costs.StartingBalance) * 100.0, ((pragueDayStartEq - eq) / pragueDayStartEq) * 100.0);
                    if (ddP > maxDailyDdPraguePct) maxDailyDdPraguePct = ddP;
                    if (!pragueHalted && ddP >= p.DailyHardLossLimitPercent)
                    {
                        pragueHalted = true;
                        CloseAll(utc, "PRAGUE_DAILY_HALT");
                    }
                    double gainP = ((eq - pragueDayStartEq) / costs.StartingBalance) * 100.0;
                    if (!dailyProfitLocked && p.DailyProfitLockPercent > 0.0 && gainP >= p.DailyProfitLockPercent)
                    {
                        dailyProfitLocked = true;
                        CloseAll(utc, "DAILY_PROFIT_LOCK");
                    }
                }

                if (vnDayStartEq > 0.0)
                {
                    double ddV = Math.Max(((vnDayStartEq - eq) / costs.StartingBalance) * 100.0, ((vnDayStartEq - eq) / vnDayStartEq) * 100.0);
                    if (ddV > maxDailyDdVnPct) maxDailyDdVnPct = ddV;
                    if (!vnHalted && ddV >= p.DailyHardLossLimitPercent)
                    {
                        vnHalted = true;
                        CloseAll(utc, "VN_DAILY_HALT");
                    }
                }

                double overallLoss = ((costs.StartingBalance - eq) / costs.StartingBalance) * 100.0;
                if (overallLoss > maxOverallLossPct) maxOverallLossPct = overallLoss;
                if (peakEquity > 0.0)
                {
                    double ptt = ((peakEquity - eq) / peakEquity) * 100.0;
                    if (ptt > maxPttDdPct) maxPttDdPct = ptt;
                }

                if (!challengeTargetLocked && p.ChallengeTargetLockPercent > 0.0 && activeTradingDays.Count >= p.MinTradingDaysForTargetLock)
                {
                    double totalGainPct = ((eq - costs.StartingBalance) / costs.StartingBalance) * 100.0;
                    if (totalGainPct >= p.ChallengeTargetLockPercent)
                    {
                        challengeTargetLocked = true;
                        CloseAll(utc, "CHALLENGE_TARGET_LOCK");
                    }
                }
            }

            void ProcessIntrabar(BarSnapshot b, DateTime endUtc)
            {
                lastBid = b.Close;
                lastAsk = lastBid + costs.FixedSpreadPrice;
                if (openPositions.Count == 0) return;

                for (int k = openPositions.Count - 1; k >= 0; k--)
                {
                    var pos = openPositions[k];
                    bool isBuy = pos.Direction == TradeType.Buy;
                    double advBid = b.Low;
                    double favBid = b.High;
                    double advAsk = b.High + costs.FixedSpreadPrice;
                    double favAsk = b.Low + costs.FixedSpreadPrice;

                    if (pos.InitialRiskPrice > 0.0)
                    {
                        double favDist = isBuy ? favBid - pos.EntryPrice : pos.EntryPrice - favAsk;
                        pos.MaxFavorableR = Math.Max(pos.MaxFavorableR, favDist / pos.InitialRiskPrice);
                    }

                    // 1. SL-First rule
                    bool slHit = isBuy ? advBid <= pos.CurrentStopLoss : advAsk >= pos.CurrentStopLoss;
                    if (slHit)
                    {
                        double slFill = isBuy ? pos.CurrentStopLoss - costs.AdverseSlippagePrice : pos.CurrentStopLoss + costs.AdverseSlippagePrice;
                        ClosePos(pos, endUtc, slFill, pos.BreakevenMoved ? "BREAKEVEN_SL" : "STOP_LOSS");
                        continue;
                    }

                    // 2. Breakeven
                    if (pos.BreakevenTriggerRR > 0.0 && !pos.BreakevenMoved && pos.InitialRiskPrice > 0.0)
                    {
                        double favDist = isBuy ? favBid - pos.EntryPrice : pos.EntryPrice - favAsk;
                        if (favDist >= pos.BreakevenTriggerRR * pos.InitialRiskPrice)
                        {
                            double beRaw = isBuy ? pos.EntryPrice + (p.BreakevenBufferTicks * costs.TickSize) : pos.EntryPrice - (p.BreakevenBufferTicks * costs.TickSize);
                            double bePx = Math.Round(beRaw / costs.TickSize, MidpointRounding.AwayFromZero) * costs.TickSize;
                            if (isBuy ? bePx > pos.CurrentStopLoss : bePx < pos.CurrentStopLoss)
                            {
                                pos.CurrentStopLoss = bePx;
                                pos.BreakevenMoved = true;
                            }
                        }
                    }

                    // 3. Take Profit
                    bool tpHit = isBuy ? favBid >= pos.TakeProfitPrice : favAsk <= pos.TakeProfitPrice;
                    if (tpHit)
                    {
                        double tpFill = isBuy ? pos.TakeProfitPrice - costs.AdverseSlippagePrice : pos.TakeProfitPrice + costs.AdverseSlippagePrice;
                        ClosePos(pos, endUtc, tpFill, "TAKE_PROFIT");
                    }
                }
            }

            var m5Slice = new List<BarSnapshot>(330);
            var m15Slice = new List<BarSnapshot>(70);
            var h1Slice = new List<BarSnapshot>(130);

            DateTime boxCurDate = DateTime.MinValue;
            double boxH = double.MinValue, boxL = double.MaxValue;
            bool boxReady = false;
            double nextBoxH = double.MinValue, nextBoxL = double.MaxValue;
            int boxInitStart = Math.Max(0, firstBar - 300);

            bool stoppedEarly = false;

            for (int i = boxInitStart; i < m5.Length; i++)
            {
                var bar = m5[i];
                if (bar.OpenTimeUtc >= simEnd) break;

                if (bar.OpenTimeUtc.Date != boxCurDate)
                {
                    if (nextBoxH > nextBoxL) { boxH = nextBoxH; boxL = nextBoxL; boxReady = true; }
                    else boxReady = false;
                    boxCurDate = bar.OpenTimeUtc.Date;
                    nextBoxH = double.MinValue; nextBoxL = double.MaxValue;
                }
                if (bar.OpenTimeUtc.Hour >= p.ShanghaiBoxStartHourUtc)
                {
                    nextBoxH = Math.Max(nextBoxH, bar.High);
                    nextBoxL = Math.Min(nextBoxL, bar.Low);
                }

                if (i < firstBar) continue;

                DateTime barCloseUtc = bar.OpenTimeUtc + m5Dur;
                CheckDayRollover(bar.OpenTimeUtc);

                var (m1Start, m1Count) = cache.M5ToM1[i];
                if (m1Count > 0)
                {
                    for (int m = 0; m < m1Count; m++)
                    {
                        var sb = m1[m1Start + m];
                        DateTime sbClose = sb.OpenTimeUtc + m1Dur;
                        CheckDayRollover(sb.OpenTimeUtc);
                        ProcessIntrabar(sb, sbClose);
                        UpdateProtection(sbClose);

                        if (stopAtEquity.HasValue && activeTradingDays.Count >= minTradingDaysForStop && ComputeEquity() >= stopAtEquity.Value)
                        {
                            CloseAll(sbClose, "TARGET_PASS");
                            UpdateProtection(sbClose);
                            if (ComputeEquity() >= stopAtEquity.Value) { stoppedEarly = true; break; }
                        }
                    }
                    if (stoppedEarly) break;
                }
                else
                {
                    ProcessIntrabar(bar, barCloseUtc);
                    UpdateProtection(barCloseUtc);
                }

                CheckDayRollover(barCloseUtc);
                lastBid = bar.Close;
                lastAsk = lastBid + costs.FixedSpreadPrice;
                closedBarCounter++;

                if (i < p.AtrPeriod + 10 || cache.M5Atr[i] <= 0.0) continue;

                // Time-stop & closed-bar M5 ATR trailing
                for (int k = openPositions.Count - 1; k >= 0; k--)
                {
                    var pos = openPositions[k];
                    if (pos.MaxHoldM5Bars > 0 && (closedBarCounter - pos.EntryClosedBarCounter) >= pos.MaxHoldM5Bars)
                    {
                        double px = pos.Direction == TradeType.Buy ? lastBid - costs.AdverseSlippagePrice : lastAsk + costs.AdverseSlippagePrice;
                        ClosePos(pos, barCloseUtc, px, "TIME_STOP");
                        continue;
                    }
                    if (pos.TrailingTriggerRR > 0.0 && pos.MaxFavorableR >= pos.TrailingTriggerRR && pos.TrailingM5AtrMult > 0.0)
                    {
                        double rawSl = pos.Direction == TradeType.Buy
                            ? bar.Close - (pos.TrailingM5AtrMult * cache.M5Atr[i])
                            : bar.Close + (pos.TrailingM5AtrMult * cache.M5Atr[i]);
                        double newSl = Math.Round(rawSl / costs.TickSize, MidpointRounding.AwayFromZero) * costs.TickSize;
                        if (pos.Direction == TradeType.Buy ? newSl > pos.CurrentStopLoss : newSl < pos.CurrentStopLoss)
                        {
                            pos.CurrentStopLoss = newSl;
                            if (pos.Direction == TradeType.Buy ? newSl >= pos.EntryPrice : newSl <= pos.EntryPrice)
                                pos.BreakevenMoved = true;
                        }
                    }
                }

                if (stopAtEquity.HasValue && activeTradingDays.Count >= minTradingDaysForStop && ComputeEquity() >= stopAtEquity.Value)
                {
                    CloseAll(barCloseUtc, "TARGET_PASS");
                    UpdateProtection(barCloseUtc);
                    if (ComputeEquity() >= stopAtEquity.Value) break;
                }

                int m15i = cache.M5ToClosedM15[i];
                int h1i = cache.M5ToClosedH1[i];
                if (m15i < Math.Max(p.AtrPeriod + 15, 30) || h1i < Math.Max(p.H1SlowEmaPeriod + 5, 55)) continue;
                bool isNewM15 = m15i != lastProcessedM15;
                lastProcessedM15 = m15i;

                if (pragueHalted || vnHalted || dailyProfitLocked || challengeTargetLocked ||
                    openPositions.Count >= p.MaxConcurrentPositions ||
                    tradesToday >= p.MaxTradesPerDay ||
                    (p.MaxConsecutiveLossesPerDay > 0 && consecLossesToday >= p.MaxConsecutiveLossesPerDay) ||
                    (p.MinBarsBetweenTrades > 0 && (closedBarCounter - lastAnyTradeBar) < p.MinBarsBetweenTrades))
                    continue;

                if (p.MinH1KaufmanEr > 0.0)
                {
                    h1Slice.Clear();
                    int h1Start = Math.Max(0, h1i - p.KaufmanErPeriod);
                    for (int k = h1Start; k <= h1i; k++) h1Slice.Add(h1[k]);
                    if (ShanghaiSqueezeStrategyCore.ComputeKaufmanEfficiencyRatio(h1Slice, p.KaufmanErPeriod) < p.MinH1KaufmanEr)
                        continue;
                }

                StrategySignal signal = null;
                if (p.EnableShanghaiBoxEngine && boxReady && (closedBarCounter - lastShanghaiTradeBar) >= p.ShanghaiCooldownM5Bars && i >= 1)
                {
                    m5Slice.Clear();
                    m5Slice.Add(m5[i - 1]);
                    m5Slice.Add(bar);
                    signal = ShanghaiSqueezeStrategyCore.EvaluateShanghaiBoxBreakout(
                        m5Slice, barCloseUtc, boxH, boxL, cache.M15Atr[m15i], cache.H1Atr[h1i], p);
                }

                if (signal == null && p.EnableM15SqueezeEngine && isNewM15 && (closedBarCounter - lastSqueezeTradeBar) >= p.SqueezeCooldownM5Bars)
                {
                    m15Slice.Clear();
                    int m15Start = Math.Max(0, m15i - 59);
                    for (int k = m15Start; k <= m15i; k++) m15Slice.Add(m15[k]);
                    h1Slice.Clear();
                    h1Slice.Add(h1[h1i]);
                    signal = ShanghaiSqueezeStrategyCore.EvaluateM15Squeeze(
                        bar, m15Slice, h1Slice, cache.H1FastEma[h1i], cache.H1SlowEma[h1i], barCloseUtc, cache.M15Atr[m15i], p);
                }

                if (signal == null) continue;
                if (!ShanghaiSqueezeStrategyCore.PassesSpreadGate(lastAsk, lastBid, cache.M5Atr[i], p.MaxSpreadAtr, p.MaxAbsoluteSpreadPrice, out _))
                    continue;

                double eq = ComputeEquity();
                double openRiskPct = 0.0;
                for (int k = 0; k < openPositions.Count; k++)
                {
                    var op = openPositions[k];
                    double remDist = op.Direction == TradeType.Buy ? Math.Max(0.0, op.EntryPrice - op.CurrentStopLoss) : Math.Max(0.0, op.CurrentStopLoss - op.EntryPrice);
                    openRiskPct += ((remDist / costs.PipSize) * costs.PipValue * op.Volume / costs.StartingBalance) * 100.0;
                }
                double ddP = pragueDayStartEq > 0.0 ? Math.Max(0.0, ((pragueDayStartEq - eq) / costs.StartingBalance) * 100.0) : 0.0;
                double ddV = vnDayStartEq > 0.0 ? Math.Max(0.0, ((vnDayStartEq - eq) / costs.StartingBalance) * 100.0) : 0.0;
                double effectiveRisk = ShanghaiSqueezeStrategyCore.ComputeEffectiveRiskPercent(
                    eq, peakEquity, eq - pragueDayStartEq, Math.Max(ddP, ddV), openRiskPct, p);
                if (effectiveRisk <= 0.0) continue;

                double fillEntry = signal.Direction == TradeType.Buy ? lastAsk + costs.AdverseSlippagePrice : lastBid - costs.AdverseSlippagePrice;
                double usedMargin = 0.0;
                for (int k = 0; k < openPositions.Count; k++)
                    usedMargin += (openPositions[k].Volume * openPositions[k].EntryPrice) / costs.Leverage;
                double freeMargin = Math.Max(0.0, eq - usedMargin);

                var sizing = ShanghaiSqueezeStrategyCore.CalculateOrderSizing(
                    signal.Direction, fillEntry, signal.RawStopLossPrice, signal.TargetRR,
                    p.MinSlPrice, p.MaxSlPrice, eq, effectiveRisk,
                    costs.PipSize, costs.PipValue, costs.TickSize,
                    costs.VolumeMin, costs.VolumeMax, costs.VolumeStep, freeMargin,
                    v => ShanghaiSqueezeStrategyCore.FloorToStep(v, costs.VolumeStep),
                    (dir, vol) => (vol * fillEntry) / costs.Leverage,
                    signal.Engine, signal.MaxHoldM5Bars);
                if (!sizing.IsValid) continue;

                double entryComm = sizing.VolumeInUnits * fillEntry * (costs.CommissionPercentPerSide / 100.0);
                balance -= entryComm;

                openPositions.Add(new SimPos
                {
                    PositionId = nextPosId++,
                    Engine = signal.Engine,
                    Direction = signal.Direction,
                    EntryTimeUtc = barCloseUtc,
                    EntryClosedBarCounter = closedBarCounter,
                    EntryPrice = fillEntry,
                    InitialStopLoss = sizing.StopLossPrice,
                    CurrentStopLoss = sizing.StopLossPrice,
                    TakeProfitPrice = sizing.TakeProfitPrice,
                    InitialRiskPrice = sizing.SlDistancePrice,
                    Volume = sizing.VolumeInUnits,
                    EntryCommission = entryComm,
                    BreakevenTriggerRR = signal.BreakevenTriggerRR,
                    TrailingTriggerRR = signal.TrailingTriggerRR,
                    TrailingM5AtrMult = signal.TrailingM5AtrMult,
                    MaxHoldM5Bars = signal.MaxHoldM5Bars
                });

                activeTradingDays.Add(curPragueDate);
                tradesToday++;
                lastAnyTradeBar = closedBarCounter;
                if (signal.Engine == EngineKind.ShanghaiBox) lastShanghaiTradeBar = closedBarCounter;
                else if (signal.Engine == EngineKind.M15Squeeze) lastSqueezeTradeBar = closedBarCounter;
            }

            if (openPositions.Count > 0)
            {
                DateTime endMark = m5.Length > 0 ? m5[^1].OpenTimeUtc + m5Dur : simEnd;
                CloseAll(endMark < simEnd ? endMark : simEnd, "END_OF_DATA");
            }
            UpdateProtection(simEnd);

            double endEq = ComputeEquity();
            double netProfit = endEq - costs.StartingBalance;
            double gp = 0.0, gl = 0.0, totalR = 0.0;
            int wins = 0;
            foreach (var t in trades)
            {
                totalR += t.RealizedR;
                if (t.NetProfit > 0.0) { wins++; gp += t.NetProfit; }
                else gl += Math.Abs(t.NetProfit);
            }

            return new BacktestResult
            {
                Label = label,
                StartUtc = simStart,
                EndUtc = simEnd,
                StartingBalance = costs.StartingBalance,
                EndingEquity = endEq,
                NetProfit = netProfit,
                RoiPercent = (netProfit / costs.StartingBalance) * 100.0,
                TotalTrades = trades.Count,
                WinningTrades = wins,
                WinRatePercent = trades.Count > 0 ? (wins * 100.0) / trades.Count : 0.0,
                ProfitFactor = gl > 0.0 ? gp / gl : (gp > 0.0 ? 99.99 : 0.0),
                TotalNetR = totalR,
                ExpectancyR = trades.Count > 0 ? totalR / trades.Count : 0.0,
                TradingDaysCount = activeTradingDays.Count,
                MaxDailyDdPraguePercent = maxDailyDdPraguePct,
                MaxDailyDdVnPercent = maxDailyDdVnPct,
                MaxOverallLossFromStartPercent = maxOverallLossPct,
                MaxPeakToTroughEquityDrawdownPercent = maxPttDdPct,
                FtmoDailyBreach = (maxDailyDdPraguePct >= 5.0 || maxDailyDdVnPct >= 5.0) ? 1 : 0,
                FtmoOverallBreach = maxOverallLossPct >= 10.0 ? 1 : 0,
                Trades = trades
            };
        }

        public static RollingTrialSummary RunIndependent30DayTrials(
            MarketDataSet data,
            BacktestConfig config,
            DateTime periodStartUtc,
            DateTime periodEndUtc,
            SimulationCostModel costModel = null,
            string label = "Trials",
            PreparedMarketCache cache = null)
        {
            var p = config?.Params ?? new ShanghaiSqueezeParams();
            var costs = costModel ?? SimulationCostModel.FtmoDefault;
            cache ??= new PreparedMarketCache(data, p.AtrPeriod, p.H1FastEmaPeriod, p.H1SlowEmaPeriod);

            int total = 0, s1Pass = 0, s2Pass = 0, dBreach = 0, oBreach = 0;
            var s1Days = new List<int>();
            double worstP = 0.0, worstV = 0.0, worstO = 0.0;

            for (DateTime wStart = periodStartUtc.Date; wStart.AddDays(30) <= periodEndUtc.Date; wStart = wStart.AddDays(1))
            {
                if (wStart.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
                DateTime wEnd = wStart.AddDays(30);
                total++;

                var r1 = Run(data, config, wStart, wEnd, costs, label, cache, costs.StartingBalance * 1.10, 4);
                worstP = Math.Max(worstP, r1.MaxDailyDdPraguePercent);
                worstV = Math.Max(worstV, r1.MaxDailyDdVnPercent);
                worstO = Math.Max(worstO, r1.MaxOverallLossFromStartPercent);
                if (r1.FtmoDailyBreach > 0) dBreach++;
                if (r1.FtmoOverallBreach > 0) oBreach++;

                if (r1.FtmoDailyBreach == 0 && r1.FtmoOverallBreach == 0 && r1.RoiPercent >= 10.0 && r1.TradingDaysCount >= 4)
                {
                    s1Pass++;
                    int d = r1.Trades.Count > 0 ? Math.Max(4, (int)Math.Ceiling((r1.Trades[^1].CloseTimeUtc - wStart).TotalDays)) : 30;
                    s1Days.Add(d);
                }

                var r2 = Run(data, config, wStart, wEnd, costs, label, cache, costs.StartingBalance * 1.05, 4);
                if (r2.FtmoDailyBreach == 0 && r2.FtmoOverallBreach == 0 && r2.RoiPercent >= 5.0 && r2.TradingDaysCount >= 4)
                    s2Pass++;
            }

            s1Days.Sort();
            return new RollingTrialSummary
            {
                Label = label,
                TotalWindows = total,
                Step1PassCount = s1Pass,
                Step1PassPercent = total > 0 ? (s1Pass * 100.0) / total : 0.0,
                Step1MedianDays = s1Days.Count > 0 ? s1Days[s1Days.Count / 2] : 0,
                Step2PassCount = s2Pass,
                Step2PassPercent = total > 0 ? (s2Pass * 100.0) / total : 0.0,
                DailyBreaches = dBreach,
                OverallBreaches = oBreach,
                WorstDailyDdPraguePercent = worstP,
                WorstDailyDdVnPercent = worstV,
                WorstOverallDdPercent = worstO
            };
        }
    }
}
