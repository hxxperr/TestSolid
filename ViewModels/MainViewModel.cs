using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using TestSolid.Services;

namespace TestSolid.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private DateTime _selectedDate;
        private bool _isLoading;
        private string _statusMessage;

        private readonly ICbrService _cbrService;
        private readonly IDatabaseService _databaseService;
        private readonly IExcelService _excelService;

        public MainViewModel()
        {
            _cbrService = new CbrService();
            _databaseService = new DatabaseService();
            _excelService = new ExcelService();

            SelectedDate = DateTime.Today;
            ProcessCommand = new RelayCommand(
                execute: async () => await ProcessDataAsync(),
                canExecute: () => !IsLoading);
        }

        public DateTime SelectedDate
        {
            get => _selectedDate;
            set => SetProperty(ref _selectedDate, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                SetProperty(ref _isLoading, value);
                ((RelayCommand)ProcessCommand).RaiseCanExecuteChanged();
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public ICommand ProcessCommand { get; }

        private async Task ProcessDataAsync()
        {
            IsLoading = true;
            StatusMessage = "Начинаем обработку...";

            try
            {
                StatusMessage = "Проверяем подключение к БД...";
                var isDbConnected = await _databaseService.TestConnectionAsync();

                if (!isDbConnected)
                {
                    StatusMessage = "ОШИБКА: Не удалось подключиться к БД! Проверьте Docker.";
                    return;
                }

                StatusMessage = "Подключение к БД успешно!";

                StatusMessage = "Получаем данные с ЦБ РФ...";
                var exchangeRates = await _cbrService.GetExchangeRatesAsync(SelectedDate);

                StatusMessage = $"Получено {exchangeRates.Currencies?.Count ?? 0} валют";

                StatusMessage = "Сохраняем данные в базу...";
                await _databaseService.SaveCurrencyRatesAsync(SelectedDate, exchangeRates.Currencies);

                StatusMessage = "Получаем данные из БД...";
                var ratesFromDb = await _databaseService.GetCurrencyRatesAsync(SelectedDate);

                StatusMessage = $"Загружено {ratesFromDb.Count} курсов из БД";

                StatusMessage = "Создаем Excel файл...";
                await _excelService.GenerateCrossRatesFileAsync(SelectedDate, ratesFromDb);

                StatusMessage = $"Готово! Файл {SelectedDate:yyyyMMdd}.xlsx создан";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"Полная ошибка: {ex}");
            }
            finally
            {
                IsLoading = false;
            }
        }
    }

    public abstract class ObservableObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged;

        public bool CanExecute(object parameter) => _canExecute?.Invoke() ?? true;

        public void Execute(object parameter) => _execute();

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}