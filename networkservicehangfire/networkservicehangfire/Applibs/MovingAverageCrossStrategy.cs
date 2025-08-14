using networkservicehangfire.Model;

namespace networkservicehangfire.Applibs
{
    public class MovingAverageCrossStrategy : BaseStrategy
    {
        private readonly int _shortWindow;
        private readonly int _longWindow;

        public MovingAverageCrossStrategy(List<PriceData> data, int shortWindow, int longWindow)
            : base(data)
        {
            _shortWindow = shortWindow;
            _longWindow = longWindow;
        }

        public override List<PriceData> GenerateSignals()
        {
            for (int i = 0; i < Data.Count; i++)
            {
                // 計算短期均線
                var shortWindowData = Data.Skip(Math.Max(0, i - _shortWindow + 1)).Take(_shortWindow);
                double shortMA = (double)shortWindowData.Average(p => p.Close);
                Data[i].ShortMA = shortMA;

                // 計算長期均線
                var longWindowData = Data.Skip(Math.Max(0, i - _longWindow + 1)).Take(_longWindow);
                double longMA = (double)longWindowData.Average(p => p.Close);
                Data[i].LongMA = longMA;

                // 訊號判斷
                Data[i].Signal = shortMA > longMA ? 1.0 : 0.0;
            }

            // 計算買賣點（訊號變化）
            double prevSignal = 0.0;
            for (int i = 0; i < Data.Count; i++)
            {
                double currSignal = Data[i].Signal;
                Data[i].Position = currSignal - prevSignal;
                prevSignal = currSignal;
            }

            return Data;
        }
    }

}
