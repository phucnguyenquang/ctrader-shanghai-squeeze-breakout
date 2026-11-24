using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;
using cAlgo.Robots;

namespace cAlgo.Backtesting
{
    public static class PresetLoader
    {
        public static BacktestConfig LoadCbotset(string path)
        {
            string json = File.ReadAllText(path);
            using var doc = JsonDocument.Parse(json);
            var cfg = new BacktestConfig();

            if (doc.RootElement.TryGetProperty("Chart", out var chartEl) &&
                chartEl.TryGetProperty("Period", out var perEl))
            {
                cfg.PrimaryTimeFrame = perEl.GetString() ?? "m5";
            }

            if (doc.RootElement.TryGetProperty("Parameters", out var paramEl))
            {
                var p = cfg.Params;
                var props = typeof(ShanghaiSqueezeParams).GetProperties(BindingFlags.Public | BindingFlags.Instance);
                var propMap = new System.Collections.Generic.Dictionary<string, PropertyInfo>(StringComparer.Ordinal);
                foreach (var pi in props) propMap[pi.Name] = pi;

                foreach (var kv in paramEl.EnumerateObject())
                {
                    if (!propMap.TryGetValue(kv.Name, out var pi))
                        throw new InvalidOperationException($"Unknown parameter '{kv.Name}' in preset '{path}'");

                    string raw = kv.Value.ValueKind == JsonValueKind.String ? kv.Value.GetString() : kv.Value.GetRawText();
                    object val = ConvertValue(raw, pi.PropertyType, kv.Name);
                    pi.SetValue(p, val);
                }
            }

            return cfg;
        }

        private static object ConvertValue(string raw, Type t, string name)
        {
            if (t == typeof(bool)) return bool.Parse(raw);
            if (t == typeof(int)) return int.Parse(raw, CultureInfo.InvariantCulture);
            if (t == typeof(double)) return double.Parse(raw, CultureInfo.InvariantCulture);
            if (t == typeof(string)) return raw ?? string.Empty;
            throw new NotSupportedException($"Unsupported parameter type '{t.Name}' for '{name}'");
        }
    }
}
