using Microsoft.WindowsAPICodePack.Taskbar;

namespace DoenaSoft.DVDProfiler.FindMergedCastCrew.Main
{
    internal sealed class WindowsProgressBarHandler : IWindowsProgressBarHandler
    {
        private bool Indeterminate
            => (this.Max == int.MaxValue);

        private bool IsRunning
            => (this.Value >= 0);

        private int Value { get; set; }

        private int Max { get; set; }

        public WindowsProgressBarHandler()
        {
            this.Value = -1;
            this.Max = int.MaxValue;
        }

        #region IWindowsProgressBarHandler

        public void Set(int value
            , int max)
        {
            this.Value = value;
            this.Max = max;

            if (TaskbarManager.IsPlatformSupported)
            {
                this.CommenceSet();
            }
        }

        #endregion

        private void CommenceSet()
        {
            if (this.IsRunning)
            {
                this.SetValue();
            }
            else
            {
                TaskbarManager.Instance.SetProgressState(TaskbarProgressBarState.NoProgress);
            }
        }

        private void SetValue()
        {
            if (this.Indeterminate)
            {
                TaskbarManager.Instance.SetProgressState(TaskbarProgressBarState.Indeterminate);
            }
            else
            {
                TaskbarManager.Instance.SetProgressState(TaskbarProgressBarState.Normal);
                TaskbarManager.Instance.SetProgressValue(this.Value, this.Max);
            }
        }
    }
}