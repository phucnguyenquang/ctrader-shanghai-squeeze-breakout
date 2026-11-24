using System;
using System.IO;
using cAlgo.Robots;

namespace cAlgo.Backtesting
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            string cmd = args.Length > 0 ? args[0].ToLowerInvariant() : "evaluate";
            string dataDir = Path.Combine("..", "SCALPING", "data");
            string presetsDir = "presets";
            string singlePreset = null;

            for (int i = 1; i < args.Length - 1; i++)
            {
                if (args[i] == "--data-dir") dataDir = args[++i];
                else if (args[i] == "--presets-dir") presetsDir = args[++i];
                else if (args[i] == "--preset") singlePreset = args[++i];
            }

            var data = CsvBarLoader.LoadFromDirectory(dataDir);
            DateTime fullStart = new DateTime(2025, 10, 20, 0, 0, 0, DateTimeKind.Utc);
            DateTime m1Start = new DateTime(2025, 11, 21, 2, 0, 0, DateTimeKind.Utc);
            DateTime splitUtc = new DateTime(2026, 7, 24, 0, 0, 0, DateTimeKind.Utc);
            DateTime fullEnd = new DateTime(2026, 11, 21, 0, 0, 0, DateTimeKind.Utc);

            if (cmd == "run" && !string.IsNullOrWhiteSpace(singlePreset))
            {
                var cfg = PresetLoader.LoadCbotset(singlePreset);
                string name = Path.GetFileNameWithoutExtension(singlePreset);
                var cache = new PreparedMarketCache(data, cfg.Params.AtrPeriod, cfg.Params.H1FastEmaPeriod, cfg.Params.H1SlowEmaPeriod);
                var res = BacktestEngine.Run(data, cfg, m1Start, fullEnd, SimulationCostModel.FtmoDefault, name, cache);
                var trials = BacktestEngine.RunIndependent30DayTrials(data, cfg, m1Start, fullEnd, SimulationCostModel.FtmoDefault, name, cache);
                Console.WriteLine(ReportFormatter.FormatSummary(res, trials));
                return 0;
            }

            string[] files = Directory.Exists(presetsDir) ? Directory.GetFiles(presetsDir, "*.cbotset") : Array.Empty<string>();
            Array.Sort(files, StringComparer.Ordinal);
            if (files.Length == 0)
            {
                EvaluatePreset("Default", data, new BacktestConfig(), fullStart, m1Start, splitUtc, fullEnd);
                return 0;
            }

            foreach (var f in files)
            {
                var cfg = PresetLoader.LoadCbotset(f);
                EvaluatePreset(Path.GetFileNameWithoutExtension(f), data, cfg, fullStart, m1Start, splitUtc, fullEnd);
            }
            return 0;
        }

        private static void EvaluatePreset(
            string name, MarketDataSet data, BacktestConfig cfg,
            DateTime fullStart, DateTime m1Start, DateTime splitUtc, DateTime fullEnd)
        {
            var cache = new PreparedMarketCache(data, cfg.Params.AtrPeriod, cfg.Params.H1FastEmaPeriod, cfg.Params.H1SlowEmaPeriod);

            var rFull13 = BacktestEngine.Run(data, cfg, fullStart, fullEnd, SimulationCostModel.FtmoDefault, $"{name} [13M]", cache);
            var tFull13 = BacktestEngine.RunIndependent30DayTrials(data, cfg, fullStart, fullEnd, SimulationCostModel.FtmoDefault, $"{name}_13M", cache);

            var rM1 = BacktestEngine.Run(data, cfg, m1Start, fullEnd, SimulationCostModel.FtmoDefault, $"{name} [12M_M1]", cache);
            var tM1 = BacktestEngine.RunIndependent30DayTrials(data, cfg, m1Start, fullEnd, SimulationCostModel.FtmoDefault, $"{name}_12M", cache);

            var rIs = BacktestEngine.Run(data, cfg, m1Start, splitUtc, SimulationCostModel.FtmoDefault, $"{name} [IS]", cache);
            var rOos = BacktestEngine.Run(data, cfg, splitUtc, fullEnd, SimulationCostModel.FtmoDefault, $"{name} [OOS]", cache);
            var rQ4 = BacktestEngine.Run(data, cfg, new DateTime(2026, 8, 23, 0, 0, 0, DateTimeKind.Utc), fullEnd, SimulationCostModel.FtmoDefault, $"{name} [Q4_Native]", cache);
            var rStress = BacktestEngine.Run(data, cfg, m1Start, fullEnd, SimulationCostModel.FtmoStress, $"{name} [STRESS]", cache);
            var tStress = BacktestEngine.RunIndependent30DayTrials(data, cfg, m1Start, fullEnd, SimulationCostModel.FtmoStress, $"{name}_STR", cache);

            Console.WriteLine(ReportFormatter.FormatSummary(rFull13, tFull13));
            Console.WriteLine(ReportFormatter.FormatSummary(rM1, tM1));
            Console.WriteLine(ReportFormatter.FormatSummary(rIs));
            Console.WriteLine(ReportFormatter.FormatSummary(rOos));
            Console.WriteLine(ReportFormatter.FormatSummary(rQ4));
            Console.WriteLine(ReportFormatter.FormatSummary(rStress, tStress));
            Console.WriteLine(new string('-', 120));
        }
    }
}
