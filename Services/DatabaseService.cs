using Microsoft.Data.SqlClient;
using TestSolid.Models;

namespace TestSolid.Services
{
    public interface IDatabaseService
    {
        Task SaveCurrencyRatesAsync(DateTime date, List<Currency> currencies);
        Task<List<CurrencyRate>> GetCurrencyRatesAsync(DateTime date);
        Task<CurrencyDb> GetOrCreateCurrencyAsync(Currency currency);
        Task<bool> TestConnectionAsync();
    }

    public class DatabaseService : IDatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService()
        {
            _connectionString = "Server=localhost,1433;Database=Test;User Id=sa;Password=S0lid@Test;TrustServerCertificate=true;";
        }

        /// <summary>
        /// Основной метод для сохранения курсов валют в БД
        /// </summary>
        /// <param name="date">Дата запроса</param>
        /// <param name="currencies">Валюты</param>
        /// <returns></returns>
        public async Task SaveCurrencyRatesAsync(DateTime date, List<Currency> currencies)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            foreach (var currency in currencies)
            {
                var currencyDb = await GetOrCreateCurrencyAsync(currency);

                var checkRateSql = @"
                    SELECT COUNT(*) FROM Rate 
                    WHERE CurrencyID = @CurrencyID AND Date = @Date";

                using var checkCmd = new SqlCommand(checkRateSql, connection);
                checkCmd.Parameters.AddWithValue("@CurrencyID", currencyDb.CurrencyID);
                checkCmd.Parameters.AddWithValue("@Date", date.Date);

                var exists = (int)await checkCmd.ExecuteScalarAsync() > 0;

                if (exists)
                {
                    var updateSql = @"
                        UPDATE Rate 
                        SET Nominal = @Nominal, Value = @Value 
                        WHERE CurrencyID = @CurrencyID AND Date = @Date";

                    using var updateCmd = new SqlCommand(updateSql, connection);
                    updateCmd.Parameters.AddWithValue("@CurrencyID", currencyDb.CurrencyID);
                    updateCmd.Parameters.AddWithValue("@Date", date.Date);
                    updateCmd.Parameters.AddWithValue("@Nominal", currency.Nominal);
                    updateCmd.Parameters.AddWithValue("@Value", currency.Value);

                    await updateCmd.ExecuteNonQueryAsync();
                }
                else
                {
                    var insertSql = @"
                        INSERT INTO Rate (CurrencyID, Date, Nominal, Value) 
                        VALUES (@CurrencyID, @Date, @Nominal, @Value)";

                    using var insertCmd = new SqlCommand(insertSql, connection);
                    insertCmd.Parameters.AddWithValue("@CurrencyID", currencyDb.CurrencyID);
                    insertCmd.Parameters.AddWithValue("@Date", date.Date);
                    insertCmd.Parameters.AddWithValue("@Nominal", currency.Nominal);
                    insertCmd.Parameters.AddWithValue("@Value", currency.Value);

                    await insertCmd.ExecuteNonQueryAsync();
                }
            }
        }
        /// <summary>
        /// Метод для проверки подключения к БД
        /// </summary>
        /// <returns></returns>
        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                using var cmd = new SqlCommand("SELECT 1", connection);
                var result = await cmd.ExecuteScalarAsync();

                return result != null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка подключения: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Метод для получения или создания валюты в таблице Currency
        /// </summary>
        /// <param name="currency">Валюта</param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public async Task<CurrencyDb> GetOrCreateCurrencyAsync(Currency currency)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var selectSql = "SELECT CurrencyID, ID, NumCode, CharCode FROM Currency WHERE CharCode = @CharCode";
            using var selectCmd = new SqlCommand(selectSql, connection);
            selectCmd.Parameters.AddWithValue("@CharCode", currency.CharCode);

            using var reader = await selectCmd.ExecuteReaderAsync();

            if (reader.HasRows && await reader.ReadAsync())
            {
                return new CurrencyDb
                {
                    CurrencyID = reader.GetInt32(0),       // ID из БД
                    ID = reader.GetString(1),              // ID из ЦБ РФ
                    NumCode = reader.GetString(2),         // Числовой код
                    CharCode = reader.GetString(3)         // Буквенный код (USD или EUR)
                };
            }

            await reader.CloseAsync();

            var insertSql = @"
                INSERT INTO Currency (ID, NumCode, CharCode) 
                OUTPUT INSERTED.CurrencyID, INSERTED.ID, INSERTED.NumCode, INSERTED.CharCode
                VALUES (@ID, @NumCode, @CharCode)";

            using var insertCmd = new SqlCommand(insertSql, connection);
            insertCmd.Parameters.AddWithValue("@ID", currency.ID);
            insertCmd.Parameters.AddWithValue("@NumCode", currency.NumCode);
            insertCmd.Parameters.AddWithValue("@CharCode", currency.CharCode);

            using var insertReader = await insertCmd.ExecuteReaderAsync();
            if (await insertReader.ReadAsync())
            {
                return new CurrencyDb
                {
                    CurrencyID = insertReader.GetInt32(0),
                    ID = insertReader.GetString(1),
                    NumCode = insertReader.GetString(2),
                    CharCode = insertReader.GetString(3)
                };
            }

            throw new Exception("Failed to create currency");
        }

        // Метод для получения курсов валют на определенную дату
        public async Task<List<CurrencyRate>> GetCurrencyRatesAsync(DateTime date)
        {
            var rates = new List<CurrencyRate>();

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // SQL запрос с JOIN между таблицами Rate и Currency
            var sql = @"
                SELECT c.CharCode, r.Nominal, r.Value 
                FROM Rate r
                INNER JOIN Currency c ON r.CurrencyID = c.CurrencyID
                WHERE r.Date = @Date";

            using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@Date", date.Date);

            using var reader = await cmd.ExecuteReaderAsync();

            // Читаем все строки результата
            while (await reader.ReadAsync())
            {
                rates.Add(new CurrencyRate
                {
                    CharCode = reader.GetString(0),    // Код валюты (USD, EUR)
                    Nominal = reader.GetInt32(1),      // Номинал (1, 10, 1000)
                    Value = reader.GetDecimal(2)       // Значение курса
                });
            }

            return rates;
        }
    }
}