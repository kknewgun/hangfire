namespace networkservicehangfire.Model
{
    public class PriceData
    {
        public DateTime Date { get; set; }
        public decimal Open { get; set; }
        public decimal High { get; set; }
        public decimal Low { get; set; }
        public decimal Close { get; set; }
        public long Volume { get; set; }
        // 交易信號欄位
        public double ShortMA { get; set; }
        public double LongMA { get; set; }
        public double Signal { get; set; }
        public double Position { get; set; }


        // 策略計算欄位
        public double RSI { get; set; }

    }
}
