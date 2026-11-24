using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using cAlgo.Robots;

namespace cAlgo.Backtesting
{
    public static class ReportFormatter
    {
        public static string FormatSummary(BacktestResult r, RollingTrialSummary trials = null)
        {
            var sb = new StringBuilder();
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "{0,-34} | T={1,3} WR={2,4:F1}% PF={3,4:F2} Net={4,9:+$#,##0;-$#,##0;$0} ({5,6:+0.0;-0.0;0.0}% / {6,5:+0.0;-0.0;0.0}R) | PTT={7,5:F2}% DayP={8,4:F2}% DayV={9,4:F2}%",
                r.Label, r.TotalTrades, r.WinRatePercent, r.ProfitFactor, r.NetProfit, r.RoiPercent, r.TotalNetR,
                r.MaxPeakToTroughEquityDrawdownPercent, r.MaxDailyDdPraguePercent, r.MaxDailyDdVnPercent);

            if (trials != null)
            {
                sb.AppendFormat(CultureInfo.InvariantCulture,
                    " | 30D: S1={0,3}/{1,-3} ({2,4:F1}%, Med={3,2}d) S2={4,3}/{5,-3} ({6,4:F1}%) Brk=({7}/{8})",
                    trials.Step1PassCount, trials.TotalWindows, trials.Step1PassPercent, trials.Step1MedianDays,
                    trials.Step2PassCount, trials.TotalWindows, trials.Step2PassPercent,
                    trials.DailyBreaches, trials.OverallBreaches);
            }
            return sb.ToString();
        }
    }
}
