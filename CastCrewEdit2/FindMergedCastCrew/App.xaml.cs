using DoenaSoft.DVDProfiler.FindMergedCastCrew.Implementations;
using System;
using System.Windows;

namespace DoenaSoft.DVDProfiler.FindMergedCastCrew
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>    
    public partial class App : Application
    {
        private uint PreviousExecutionState { get; set; }

        [STAThread]
        protected override void OnStartup(StartupEventArgs e)
        {
            this.PreviousExecutionState = NativeMethods.SetThreadExecutionState(NativeMethods.ES_CONTINUOUS | NativeMethods.ES_SYSTEM_REQUIRED);

            IWindowFactory windowFactory = new WindowFactory();

            windowFactory.OpenMainWindow();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (this.PreviousExecutionState != 0)
            {
                NativeMethods.SetThreadExecutionState(this.PreviousExecutionState);
            }

            base.OnExit(e);
        }
    }
}