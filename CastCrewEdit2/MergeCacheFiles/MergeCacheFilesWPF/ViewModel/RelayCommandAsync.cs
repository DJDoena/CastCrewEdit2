using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.MergeCacheFiles
{
    internal sealed class RelayCommandAsync : RelayCommand
    {
        public RelayCommandAsync(Action executeCallback
            , Func<bool> canExecuteCallback = null)
            : base(executeCallback, canExecuteCallback)
        { }

        #region ICommand Members
        public override void Execute(object parameter)
        {
            if (this.CanExecute(parameter))
            {
                Task task;

                task = Task.Run(this.ExecuteCallback);
                task.ContinueWith(t => CommandManager.InvalidateRequerySuggested(), TaskScheduler.FromCurrentSynchronizationContext());
            }
        }
        #endregion
    }
}