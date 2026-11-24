using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using cAlgo.Robots;

namespace cAlgo.Backtesting
{
    public static class CsvBarLoader
    {
        public static MarketDataSet LoadFromDirectory(string dataDir)
        {
            return new MarketDataSet
            {
                H1Bars = LoadCsv(Path.Combine(dataDir, "ftmo_xauusd_h1.csv")),
                M15Bars = LoadCsv(Path.Combine(dataDir, "ftmo_xauusd_m15.csv")),
                M5Bars = LoadCsv(Path.Combine(dataDir, "ftmo_xauusd_m5.csv")),
                M1Bars = LoadCsv(Path.Combine(dataDir, "ftmo_xauusd_m1.csv"))
            };
        }

        public static BarSnapshot[] LoadCsv(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("CSV file not found", path);

            var list = new List<BarSnapshot>(8192);
            using var sr = new StreamReader(path);
            string header = sr.ReadLine();
            if (header == null) return Array.Empty<BarSnapshot>();

            string line;
            while ((line = sr.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split(',');
                if (p.Length < 6) continue;
                list.Add(new BarSnapshot
                {
                    OpenTimeUtc = DateTime.Parse(p[0], CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal),
                    Open = double.Parse(p[1], CultureInfo.InvariantCulture),
                    High = double.Parse(p[2], CultureInfo.InvariantCulture),
                    Low = double.Parse(p[3], CultureInfo.InvariantCulture),
                    Close = double.Parse(p[4], CultureInfo.InvariantCulture),
                    TickVolume = double.Parse(p[5], CultureInfo.InvariantCulture)
                });
            }
            return list.ToArray();
        }
    }
}
