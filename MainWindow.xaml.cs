using System.Windows;
using TestSolid.ViewModels;

namespace TestSolid
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }
    }
}