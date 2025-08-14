using networkservicehangfire.Model;

namespace networkservicehangfire.Applibs
{
    public abstract class BaseStrategy
    {
        protected List<PriceData> Data;

        public BaseStrategy(List<PriceData> data)
        {
            Data = data;
        }

        // 執行策略並回傳結果（可用原始 Data 或新 List）
        public abstract List<PriceData> GenerateSignals();
    }
}
