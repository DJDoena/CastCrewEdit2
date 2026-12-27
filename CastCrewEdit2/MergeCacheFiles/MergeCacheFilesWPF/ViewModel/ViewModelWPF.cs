using DoenaSoft.AbstractionLayer.IOServices;
using DoenaSoft.AbstractionLayer.UIServices;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.MergeCacheFiles
{
    internal sealed class ViewModelWPF : ViewModel, IViewModelWPF
    {
        // for access only use the property to make sure it's thread-safe
        private bool m_TaskIsRunning;

        // for access only use the property to make sure it's thread-safe
        private int m_ProgressValue;

        // for access only use the property to make sure it's thread-safe
        private int m_ProgressMax;

        public ViewModelWPF(IUIServices uiServices
            , IIOServices ioServices
            , IModel model)
            : base(uiServices, ioServices, model)
        {
            model.ProgressMaxChanged += this.OnModelProgressMaxChanged;
            model.ProgressValueChanged += this.OnModelProgressValueChanged;
            m_TaskIsRunning = false;
            m_ProgressValue = 0;
            m_ProgressMax = int.MaxValue;
        }

        #region INotifyPropertyChanged Members

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion

        #region IViewModel Members

        public override string LeftFileName
        {
            get
            {
                return (base.LeftFileName);
            }
            protected set
            {
                base.LeftFileName = value;
                this.OnPropertyChanged("LeftFileName");
            }
        }

        public override string RightFileName
        {
            get
            {
                return (base.RightFileName);
            }
            protected set
            {
                base.RightFileName = value;
                this.OnPropertyChanged("RightFileName");
            }
        }

        public override string TargetFileName
        {
            get
            {
                return (base.TargetFileName);
            }
            protected set
            {
                base.TargetFileName = value;
                this.OnPropertyChanged("TargetFileName");
            }
        }

        public override void Merge()
        {
            this.SetTaskIsRunning();
            base.Merge();
            this.UnsetTaskIsRunning();
        }

        public override void MergeThirdFile()
        {
            this.SetTaskIsRunning();
            base.MergeThirdFile();
            this.UnsetTaskIsRunning();
        }

        public override bool CanExecuteMerge()
        {
            return ((this.CanExecute()) && (base.CanExecuteMerge()));
        }

        public override bool CanExecuteMergeIntoThirdFile()
        {
            return ((this.CanExecute()) && (base.CanExecuteMergeIntoThirdFile()));
        }

        public override bool CanExecuteClearFileNames()
        {
            return ((this.CanExecute()) && (base.CanExecuteClearFileNames()));
        }
        #endregion

        #region IViewModelWPF Members

        public ICommand SelectLeftFileCommand
        {
            get
            {
                return (new RelayCommand(this.SelectLeftFileName, this.CanExecute));
            }
        }

        public ICommand SelectRightFileCommand
        {
            get
            {
                return (new RelayCommand(this.SelectRightFileName, this.CanExecute));
            }
        }

        public ICommand SelectTargetFileCommand
        {
            get
            {
                return (new RelayCommand(this.SelectTargetFileName, this.CanExecute));
            }
        }

        public ICommand MergeCommand
        {
            get
            {
                return (new RelayCommandAsync(this.Merge, this.CanExecuteMerge));
            }
        }

        public ICommand MergeIntoThirdFileCommand
        {
            get
            {
                return (new RelayCommandAsync(this.MergeThirdFile, this.CanExecuteMergeIntoThirdFile));
            }
        }

        public ICommand ClearFileNamesCommand
        {
            get
            {
                return (new RelayCommand(this.ClearFileNames, this.CanExecuteClearFileNames));
            }
        }

        public bool TaskIsRunning
        {
            get
            {
                Func<bool> func;

                func = delegate ()
                    {
                        return (m_TaskIsRunning);
                    };
                if (Application.Current.Dispatcher.CheckAccess())
                {
                    return (func());
                }
                else
                {
                    return (Application.Current.Dispatcher.Invoke<bool>(func));
                }
            }
            set
            {
                Action action;

                action = delegate ()
                    {
                        m_TaskIsRunning = value;
                        this.OnPropertyChanged("TaskIsRunning");
                    };
                if (Application.Current.Dispatcher.CheckAccess())
                {
                    action();
                }
                else
                {
                    Application.Current.Dispatcher.Invoke(action);
                }
            }
        }

        public int ProgressMax
        {
            get
            {
                Func<int> func;

                func = delegate ()
                    {
                        return (m_ProgressMax);
                    };
                if (Application.Current.Dispatcher.CheckAccess())
                {
                    return (func());
                }
                else
                {
                    return (Application.Current.Dispatcher.Invoke<int>(func));
                }
            }
            private set
            {
                Action action;

                action = delegate ()
                    {
                        m_ProgressMax = value;
                        this.OnPropertyChanged("ProgressMax");
                        this.OnPropertyChanged("ProgressInfinity");
                    };
                if (Application.Current.Dispatcher.CheckAccess())
                {
                    action();
                }
                else
                {
                    Application.Current.Dispatcher.Invoke(action);
                }
            }
        }

        public int ProgressValue
        {
            get
            {
                Func<int> func;

                func = delegate ()
                    {
                        return (m_ProgressValue);
                    };
                if (Application.Current.Dispatcher.CheckAccess())
                {
                    return (func());
                }
                else
                {
                    return (Application.Current.Dispatcher.Invoke<int>(func));
                }
            }
            private set
            {
                Action action;

                action = delegate ()
                    {
                        m_ProgressValue = value;
                        this.OnPropertyChanged("ProgressValue");
                    };
                if (Application.Current.Dispatcher.CheckAccess())
                {
                    action();
                }
                else
                {
                    Application.Current.Dispatcher.Invoke(action);
                }
            }
        }

        public bool ProgressInfinity
        {
            get
            {
                Func<bool> func;

                func = delegate ()
                    {
                        return (m_ProgressMax == int.MaxValue);
                    };
                if (Application.Current.Dispatcher.CheckAccess())
                {
                    return (func());
                }
                else
                {
                    return (Application.Current.Dispatcher.Invoke<bool>(func));
                }
            }
        }

        #endregion

        private void OnModelProgressValueChanged(object sender, EventArgs<int> e)
        {
            this.ProgressValue = e.Value;
        }

        private void OnModelProgressMaxChanged(object sender, EventArgs<int> e)
        {
            if (e.Value >= 0)
            {
                this.ProgressMax = e.Value;
            }
            else
            {
                this.ProgressMax = int.MaxValue;
            }
        }

        private void OnPropertyChanged(string attribute)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(attribute));
            }
        }

        private void SetTaskIsRunning()
        {
            this.TaskIsRunning = true;
        }

        public void UnsetTaskIsRunning()
        {
            this.TaskIsRunning = false;
        }

        private bool CanExecute()
        {
            return (this.TaskIsRunning == false);
        }
    }
}