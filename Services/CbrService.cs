using System.IO;
using System.Net.Http;
using System.Xml.Serialization;
using TestSolid.Models;

namespace TestSolid.Services
{
    public interface ICbrService
    {
        Task<ValCurs> GetExchangeRatesAsync(DateTime date);
    }

    public class CbrService : ICbrService
    {
        private readonly HttpClient _httpClient;

        public CbrService()
        {
            _httpClient = new HttpClient();
        }

        /// <summary>
        /// Основной метод получения курсов валют
        /// </summary>
        /// <param name="date"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public async Task<ValCurs> GetExchangeRatesAsync(DateTime date)
        {
            var dateStr = date.ToString("dd/MM/yyyy");

            var url = $"https://www.cbr.ru/scripts/XML_daily.asp?date_req={dateStr}";

            try
            {
                var response = await _httpClient.GetStringAsync(url);
                var serializer = new XmlSerializer(typeof(ValCurs));
                using var reader = new StringReader(response);

                return (ValCurs)serializer.Deserialize(reader);
            }
            catch (Exception ex) 
            {
                throw new Exception($"Ошибка при получении данных с ЦБ РФ: {ex.Message}");
            }
        }
    }
}