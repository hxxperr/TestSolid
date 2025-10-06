using ClosedXML.Excel;
using System.IO;
using TestSolid.Models;

namespace TestSolid.Services
{
    public interface IExcelService
    {
        Task GenerateCrossRatesFileAsync(DateTime date, List<CurrencyRate> rates);
    }

    /// <summary>
    /// Реализация сервиса для работы с Excel через библиотеку ClosedXML
    /// </summary>
    public class ExcelService : IExcelService
    {
        public async Task GenerateCrossRatesFileAsync(DateTime date, List<CurrencyRate> rates)
        {
            try
            {
                await Task.Run(() =>
                {
                    using var workbook = new XLWorkbook();

                    // Добавляем рубль как базовую валюту
                    rates.Insert(0, new CurrencyRate
                    {
                        CharCode = "RUB",
                        Nominal = 1,
                        Value = 1,
                        Name = "Российский рубль"
                    });

                    foreach (var baseCurrency in rates)
                    {
                        var worksheet = workbook.Worksheets.Add(baseCurrency.CharCode);

                        // Заголовок
                        worksheet.Cell(1, 1).Value = $"Кросс-курсы валют на {date:dd.MM.yyyy}";
                        worksheet.Cell(1, 1).Style.Font.Bold = true;
                        worksheet.Cell(1, 1).Style.Font.FontSize = 14;
                        worksheet.Range(1, 1, 1, 3).Merge();

                        // Подзаголовок
                        worksheet.Cell(2, 1).Value = $"Базовая валюта: {baseCurrency.Name} - {baseCurrency.CharCode}";
                        worksheet.Cell(2, 1).Style.Font.Bold = true;
                        worksheet.Range(2, 1, 2, 3).Merge();

                        // Заголовки таблицы
                        worksheet.Cell(4, 1).Value = "Валюта";
                        worksheet.Cell(4, 2).Value = "Номинал";
                        worksheet.Cell(4, 3).Value = "Курс";

                        var headerRange = worksheet.Range(4, 1, 4, 3);
                        headerRange.Style.Font.Bold = true;
                        headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

                        // Данные
                        int row = 5;
                        foreach (var targetCurrency in rates)
                        {
                            if (baseCurrency.CharCode == targetCurrency.CharCode)
                                continue;

                            var crossRate = CalculateCrossRate(baseCurrency, targetCurrency, rates);

                            worksheet.Cell(row, 1).Value = targetCurrency.CharCode;
                            worksheet.Cell(row, 2).Value = targetCurrency.Nominal;
                            worksheet.Cell(row, 3).Value = crossRate;
                            worksheet.Cell(row, 3).Style.NumberFormat.Format = "0.0000";

                            row++;
                        }

                        // Почему-то пытается получить доступ к C:\Windows\Fonts\Mysql из-за чего падает
                        //worksheet.Columns().AdjustToContents(); 
                        worksheet.Column(1).Width = 30;  // Валюта
                        worksheet.Column(2).Width = 30;  // Номинал  
                        worksheet.Column(3).Width = 30;  // Курс
                    }

                    // Вариант сохранить на рабочем столе
                    var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    var fileName = Path.Combine(desktopPath, $"{date:yyyyMMdd}.xlsx");
                    workbook.SaveAs(fileName);

                    // Вариант сохранить прямо в папке проекта
                    //var fileName = $"{date:yyyyMMdd}.xlsx";
                    //workbook.SaveAs(fileName);
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка создания Excel: {ex.Message}");
                throw;
            }
            
        }

        private static decimal CalculateCrossRate(CurrencyRate baseCurrency, CurrencyRate targetCurrency, List<CurrencyRate> allRates)
        {
            // Конвертируем через RUB
            var baseInRub = baseCurrency.UnitValue;
            var targetInRub = targetCurrency.UnitValue;

            return targetInRub / baseInRub;
        }
    }
}