using hangfireservice.Model;
using System;
using System.Collections.Generic;
using System.Linq;

namespace hangfireservice.Applibs
{
    public class RSIStrategy : BaseStrategy
    {
        private readonly int _window;
        private readonly double _overbought;
        private readonly double _oversold;

        public RSIStrategy(List<PriceData> data, int window = 14, double overbought = 70, double oversold = 30)
            : base(data)
        {
            _window = window;
            _overbought = overbought;
            _oversold = oversold;
        }

        public override List<PriceData> GenerateSignals()
        {
            // 計算漲跌差分 (deltas)
            var closePrices = Data.Select(d => d.Close).ToList();
            var deltas = new List<double> { 0 }; // 第一天無變化
            for (int i = 1; i < closePrices.Count; i++)
                deltas.Add((double)closePrices[i] - (double)closePrices[i - 1]);

            // 計算 gain 和 loss
            var gains = deltas.Select(d => d > 0 ? d : 0).ToList();
            var losses = deltas.Select(d => d < 0 ? -d : 0).ToList();

            // 計算平均漲跌幅（Rolling Average）
            var avgGains = RollingAverage(gains, _window);
            var avgLosses = RollingAverage(losses, _window);

            for (int i = 0; i < Data.Count; i++)
            {
                double rs = (avgLosses[i] == 0) ? 100 : avgGains[i] / avgLosses[i];
                double rsi = 100 - (100 / (1 + rs));
                if (double.IsNaN(rsi)) rsi = 0;

                Data[i].RSI = rsi;

                // 產生訊號
                if (rsi < _oversold)
                    Data[i].Signal = 1.0;  // 買入
                else if (rsi > _overbought)
                    Data[i].Signal = -1.0; // 賣出
                else
                    Data[i].Signal = 0.0;  // 中立
            }

            // 產生持倉變化 (positions)
            double prevSignal = 0.0;
            for (int i = 0; i < Data.Count; i++)
            {
                Data[i].Position = Data[i].Signal - prevSignal;
                prevSignal = Data[i].Signal;
            }

            return Data;
        }

        private List<double> RollingAverage(List<double> values, int window)
        {
            var result = new List<double>();
            for (int i = 0; i < values.Count; i++)
            {
                int start = Math.Max(0, i - window + 1);
                int count = i - start + 1;
                double avg = values.Skip(start).Take(count).Average();
                result.Add(avg);
            }
            return result;
        }
    }
}
