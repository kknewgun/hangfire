using Dapper;
using networkservicehangfire.Model;
using System.Data.SqlClient;

namespace networkservicehangfire.Applibs
{
    public class DataLoader
    {
        private readonly string _connectionString;

        public DataLoader(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<PriceData> GetData(string stockId, string startDate, string endDate)
        {
            const string sql = @"
            SELECT 
                TradeDate as [Date], 
                OpenPrice as [Open], 
                HighPrice as [High], 
                LowPrice as [Low], 
                ClosePrice as [Close], 
                Volume
            FROM daily_prices
            WHERE StockID = @StockID
              AND TradeDate BETWEEN @StartDate AND @EndDate
            ORDER BY TradeDate ASC";

            using (var connection = new SqlConnection(_connectionString))
            {
                return connection.Query<PriceData>(sql, new
                {
                    StockID = stockId.Replace(".TW", ""),
                    StartDate = startDate,
                    EndDate = endDate
                }).ToList();
            }
        }
    }
}
