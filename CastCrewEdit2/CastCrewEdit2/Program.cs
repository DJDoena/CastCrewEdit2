using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using DoenaSoft.DVDProfiler.DVDProfilerHelper;
using DoenaSoft.ToolBox.Generics;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2;

public static class Program
{
    public static readonly CastCrewEditAdapterEventHandler AdapterEventHandler;

    private static readonly string _errorFile;

    private static readonly WindowHandle _windowHandle;

    //private static readonly bool _isAtLeastWindows10Update1803;

    //private static readonly bool _runsAsElevated;

    //internal static BrowserControlSelection SelectedBrowserControl;

    static Program()
    {
        //_isAtLeastWindows10Update1803 = GetIsAtLeastWindows10Update1803();

        //_runsAsElevated = false;

        _windowHandle = new WindowHandle();

        _errorFile = Path.Combine(Path.GetTempPath(), "CastCrewEdit2Crash.xml");

        //SelectedBrowserControl = BrowserControlSelection.Undefined;

        AdapterEventHandler = new CastCrewEditAdapterEventHandler();
    }

    //private static bool GetIsAtLeastWindows10Update1803()
    //{
    //    var isAtLeastWindows10Update1803 = false;

    //    var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");

    //    var productName = key.GetValue("ProductName") as string ?? string.Empty;

    //    if (productName.StartsWith("Windows 10"))
    //    {
    //        var releaseIdString = key.GetValue("ReleaseId") as string ?? string.Empty;

    //        if (int.TryParse(releaseIdString, out var releaseId) && releaseId >= 1803)
    //        {
    //            isAtLeastWindows10Update1803 = true;
    //        }
    //    }
    //    else if (productName.StartsWith("Windows 11"))
    //    {
    //        isAtLeastWindows10Update1803 = true;
    //    }

    //    return isAtLeastWindows10Update1803;
    //}

    [STAThread]
    public static void Main(string[] args)
    {
#pragma warning disable CS0219 // Variable is assigned but its value is never used
        var embedded = false;
#pragma warning restore CS0219 // Variable is assigned but its value is never used
        var processes = Process.GetProcessesByName("CastCrewEdit2");

        if (processes.Length > 1)
        {
            if (MessageBox.Show(_windowHandle, MessageBoxTexts.AnotherInstanceRunning, MessageBoxTexts.ContinueHeader, MessageBoxButtons.YesNo, MessageBoxIcon.Error) == DialogResult.No)
            {
                return;
            }
        }

        if (args != null && args.Length > 0)
        {
            for (var argIndex = 0; argIndex < args.Length; argIndex++)
            {
                var arg = args[argIndex].ToLowerInvariant();

                if (arg == "/lang=de")
                {
                    Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("de");
                }
                else if (arg == "/lang=en")
                {
                    Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo("en");
                }
                else if (arg == "/debug")
                {
                    AppState.DebugMode = true;
                }
                else if (arg == "embedded")
                {
                    embedded = true;
                }
                //else if (arg is "/forceoldbrowser" or "/browser=ie6")
                //{
                //    SelectedBrowserControl = BrowserControlSelection.FormsDefault;
                //}
                //else if (arg == "/browser=webview")
                //{
                //    SelectedBrowserControl = BrowserControlSelection.WebView;
                //}
                //else if (arg == "/browser=webview2")
                //{
                //    Environment.SetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS", "--lang=en-US");

                //    SelectedBrowserControl = BrowserControlSelection.WebView2;
                //}
            }
        }

        MessageBoxTexts.Culture = Thread.CurrentThread.CurrentUICulture;
        Environment.SetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS", "--lang=en-US");

        AppState.Report = ShowMessage;

        try
        {
            if (!Directory.Exists(AppState.DataPath))
            {
                Directory.CreateDirectory(AppState.DataPath);
            }
            if (File.Exists(AppState.DataPath + "Persons.xml"))
            {
                MessageBox.Show(_windowHandle, MessageBoxTexts.UpdatePersonsXml, MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Error);

                return;
            }
            if (File.Exists(AppState.SettingsFile))
            {
                try
                {
                    AppState.Settings = XmlSerializer<Settings>.Deserialize(AppState.SettingsFile);
                }
                catch
                {
                    MessageBox.Show(_windowHandle, string.Format(MessageBoxTexts.FileCantBeRead, AppState.SettingsFile), MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            CreateSettings();

            AppState.CreateCaches();

            IMDbParser.Initialize(ShowMessage);

            WebSiteReader.BrowserFallback = BrowserForm.ReadHtml;

#if !UnitTest

            Application.EnableVisualStyles();

            if (!embedded)
            {
                Application.SetCompatibleTextRenderingDefault(false);
            }

            try
            {
                RunMainWindow(args, embedded);
            }
            finally
            {
                try
                {
                    XmlSerializer<Settings>.Serialize(AppState.SettingsFile, AppState.Settings);
                }
                catch
                {
                    MessageBox.Show(_windowHandle, string.Format(MessageBoxTexts.FileCantBeWritten, AppState.SettingsFile), MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                AppState.FlushPersonCache();
            }
#endif


        }
        catch (Exception ex)
        {
            try
            {
                MessageBox.Show(_windowHandle, string.Format(MessageBoxTexts.CriticalError, ex.Message, _errorFile), MessageBoxTexts.CriticalErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Stop);

                if (File.Exists(_errorFile))
                {
                    File.Delete(_errorFile);
                }

                var exceptionXml = new ExceptionXml(ex);

                XmlSerializer<ExceptionXml>.Serialize(_errorFile, exceptionXml);

                AppState.WriteError(ex, true);
            }
            catch
            {
                MessageBox.Show(_windowHandle, string.Format(MessageBoxTexts.FileCantBeWritten, _errorFile), MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        AdapterEventHandler.RaiseProgramClosed();
    }

    private static void ShowMessage(MessageEntry entry)
        => entry.Show(_windowHandle);

    private static void RunMainWindow(string[] args, bool embedded)
    {
        var skipversioncheck = false;

        if (args?.Length > 0)
        {
            for (var argIndex = 0; argIndex < args.Length; argIndex++)
            {
                var arg = args[argIndex].ToLowerInvariant();

                if (arg == "/skipversioncheck")
                {
                    skipversioncheck = true;

                    break;
                }
            }
        }

        //if (SelectedBrowserControl == BrowserControlSelection.Undefined)
        //{
        //    if (_isAtLeastWindows10Update1803 && !_runsAsElevated)
        //    {
        //        SelectedBrowserControl = BrowserControlSelection.WebView;
        //    }
        //    else
        //    {
        //        SelectedBrowserControl = BrowserControlSelection.FormsDefault;
        //    }
        //}

        using var mainForm = new MainForm(skipversioncheck);

        AdapterEventHandler.MainForm = mainForm;

        if (!embedded)
        {
            Application.Run(mainForm);
        }
        else
        {
            mainForm.ShowDialog();
        }

        AdapterEventHandler.MainForm = null;
    }

    private static void CreateSettings()
    {
        AppState.CreateSettings();

        var settings = AppState.Settings;

        EnsureSetting(ref settings.MainForm);

        EnsureSetting(ref settings.EpisodesForm);

        EnsureSetting(ref settings.EpisodeForm);

        EnsureSetting(ref settings.SettingsForm);

        EnsureSetting(ref settings.EditConfigFilesForm);

        EnsureSetting(ref settings.EditKnownNamesConfigFileForm);
    }

    private static void EnsureSetting(ref SizableForm form)
    {
        if (form == null || !IsOnScreen(form))
        {
            form = new SizableForm();
        }
    }

    private static bool IsOnScreen(SizableForm form)
    {
        foreach (var screen in Screen.AllScreens)
        {
            var formRectangle = new Rectangle(form.Left, form.Top, form.Width, form.Height);

            if (screen.WorkingArea.Contains(formRectangle))
            {
                return true;
            }
        }

        return false;
    }

    private static void EnsureSetting(ref BaseForm form)
    {
        if (form == null || !IsOnScreen(form))
        {
            form = new SizableForm();
        }
    }

    private static bool IsOnScreen(BaseForm form)
    {
        foreach (var screen in Screen.AllScreens)
        {
            var formTopLeft = new Point(form.Left, form.Top);

            if (screen.WorkingArea.Contains(formTopLeft))
            {
                return true;
            }
        }

        return false;
    }
}
