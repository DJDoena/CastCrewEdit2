using System.Windows;

namespace DoenaSoft.DVDProfiler.FindMergedCastCrew.Output
{
    /// <summary>
    /// Interaction logic for OutputWindow.xaml
    /// </summary>
    public partial class OutputWindow : Window
    {
        public OutputWindow()
        {
            this.InitializeComponent();
        }

        private void OnLoaded(object sender
            , RoutedEventArgs e)
        {
            var viewModel = (IOutputViewModel)this.DataContext;

            WB.NavigateToString(viewModel.Source);
        }
    }
}
