using DoenaSoft.DVDProfiler.CastCrewEdit2.Extended;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;

internal partial class EpisodesForm : CastCrewEdit2BaseForm
{
    private readonly List<EpisodeInfo> _episodes;

    static EpisodesForm()
    {
        //NotSeriesCrew
        //    = new Regex("(?'BeginOfLine'.+)<table border=\"0\" cellpadding=\"1\" cellspacing=\"1\"><tr><td align=\"left\"><b>Series Crew</b>"
        //    , RegexOptions.Compiled);
    }

    public EpisodesForm(List<EpisodeInfo> episodes)
    {
        _episodes = episodes;

        this.InitializeComponent();

        _progressBar = ProgressBar;

        this.Icon = Properties.Resource.djdsoft;
    }

    private void OnEpisodesFormLoad(object sender, EventArgs e)
    {
        this.LayoutForm();

        this.CreateDataGridViewColumns();

        foreach (var episode in _episodes)
        {
            var row = DataGridView.Rows[DataGridView.Rows.Add()];

            row.DefaultCellStyle.BackColor = Color.White;
            row.Cells[SecondaryColumnNames.SeasonNumber].Value = episode.SeasonNumber;
            row.Cells[SecondaryColumnNames.EpisodeNumber].Value = episode.EpisodeNumber;
            row.Cells[SecondaryColumnNames.EpisodeName].Value = episode.EpisodeName;
            row.Cells[ColumnNames.Link].Value = episode.Link;
            row.Tag = episode;
        }

        this.RegisterEvents();

        var resources = new ComponentResourceManager(typeof(EpisodesForm));

        if (!string.IsNullOrEmpty(_tvShowTitle))
        {
            this.Text = resources.GetString("$this.Text") + " - " + _tvShowTitle;
        }
        else
        {
            this.Text = resources.GetString("$this.Text");
        }
    }

    private void RegisterEvents()
    {
        SettingsToolStripMenuItem.Click += this.OnSettingsToolStripMenuItemClick;

        FirstnamePrefixesToolStripMenuItem.Click += this.OnFirstnamePrefixesToolStripMenuItemClick;

        LastnamePrefixesToolStripMenuItem.Click += this.OnLastnamePrefixesToolStripMenuItemClick;

        LastnameSuffixesToolStripMenuItem.Click += this.OnLastnameSuffixesToolStripMenuItemClick;

        KnownNamesToolStripMenuItem.Click += this.OnKnownNamesToolStripMenuItemClick;

        IgnoreCustomInIMDbCreditTypeToolStripMenuItem.Click += this.OnIgnoreCustomInIMDbCreditTypeToolStripMenuItemClick;

        IgnoreIMDbCreditTypeInOtherToolStripMenuItem.Click += this.OnIgnoreIMDbCreditTypeInOtherToolStripMenuItemClick;

        ForcedFakeBirthYearsToolStripMenuItem.Click += this.OnForcedFakeBirthYearsToolStripMenuItemClick;

        IMDbToDVDProfilerTransformationDataToolStripMenuItem.Click += this.OnIMDbToDVDProfilerTransformationDataToolStripMenuItemClick;

        ReadmeToolStripMenuItem.Click += this.OnReadmeToolStripMenuItemClick;

        AboutToolStripMenuItem.Click += this.OnAboutToolStripMenuItemClick;

        DataGridView.CellContentClick += this.OnDataGridViewCellContentClick;
    }

    private void CreateDataGridViewColumns()
    {
        var seasonNumberDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = SecondaryColumnNames.SeasonNumber,
            HeaderText = DataGridViewTexts.SeasonNumber,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
        };

        var episodeNumberDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = SecondaryColumnNames.EpisodeNumber,
            HeaderText = DataGridViewTexts.EpisodeNumber,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
        };

        var episodeDataGridViewTextBoxColumn = new DataGridViewTextBoxColumn()
        {
            Name = SecondaryColumnNames.EpisodeName,
            HeaderText = DataGridViewTexts.EpisodeName,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
        };


        var episodeLinkColumn = new DataGridViewLinkColumn
        {
            Name = ColumnNames.Link,
            HeaderText = DataGridViewTexts.Link,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells,
            Resizable = DataGridViewTriState.True,
        };

        DataGridView.Columns.AddRange(seasonNumberDataGridViewTextBoxColumn, episodeNumberDataGridViewTextBoxColumn, episodeDataGridViewTextBoxColumn, episodeLinkColumn);
    }

    private void LayoutForm()
    {
        if (AppState.Settings.EpisodesForm.WindowState == SavedWindowState.Normal)
        {
            this.Left = AppState.Settings.EpisodesForm.Left;
            this.Top = AppState.Settings.EpisodesForm.Top;

            if (AppState.Settings.EpisodesForm.Width > this.MinimumSize.Width)
            {
                this.Width = AppState.Settings.EpisodesForm.Width;
            }
            else
            {
                this.Width = this.MinimumSize.Width;
            }

            if (AppState.Settings.EpisodesForm.Height > this.MinimumSize.Height)
            {
                this.Height = AppState.Settings.EpisodesForm.Height;
            }
            else
            {
                this.Height = this.MinimumSize.Height;
            }
        }
        else
        {
            this.Left = AppState.Settings.EpisodesForm.RestoreBounds.X;
            this.Top = AppState.Settings.EpisodesForm.RestoreBounds.Y;

            if (AppState.Settings.EpisodesForm.RestoreBounds.Width > this.MinimumSize.Width)
            {
                this.Width = AppState.Settings.EpisodesForm.RestoreBounds.Width;
            }
            else
            {
                this.Width = this.MinimumSize.Width;
            }

            if (AppState.Settings.EpisodesForm.RestoreBounds.Height > this.MinimumSize.Height)
            {
                this.Height = AppState.Settings.EpisodesForm.RestoreBounds.Height;
            }
            else
            {
                this.Height = this.MinimumSize.Height;
            }
        }

        if (AppState.Settings.EpisodesForm.WindowState != SavedWindowState.Minimized)
        {
            this.WindowState = AppState.Settings.EpisodesForm.WindowState.ToFormWindowState();
        }
    }

    private void OnDataGridViewCellContentClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
        {
            return;
        }

        if (DataGridView.Columns[e.ColumnIndex].Name == ColumnNames.Link)
        {
            Process.Start(IMDbParser.TitleUrl + DataGridView.Rows[e.RowIndex].Cells[ColumnNames.Link].Value.ToString());
        }
    }

    private void OnEpisodeFormClosing(object sender, FormClosingEventArgs e)
    {
        AppState.Settings.EpisodesForm.Left = this.Left;
        AppState.Settings.EpisodesForm.Top = this.Top;
        AppState.Settings.EpisodesForm.Width = this.Width;
        AppState.Settings.EpisodesForm.Height = this.Height;
        AppState.Settings.EpisodesForm.WindowState = this.WindowState.ToSavedWindowState();
        AppState.Settings.EpisodesForm.RestoreBounds = this.RestoreBounds.ToWindowBounds();
    }

    private void OnScanEpisodesButtonClick(object sender, EventArgs e)
    {
        if (DataGridView.SelectedRows == null || DataGridView.SelectedRows.Count == 0)
        {
            MessageBox.Show(this, MessageBoxTexts.NoEpisodeSelected, MessageBoxTexts.NoEpisodeSelectedHeader, MessageBoxButtons.OK, MessageBoxIcon.Warning);

            return;
        }
        else
        {
            try
            {
                this.ScanRows(DataGridView.SelectedRows);
            }
            catch (AggregateException ex)
            {
                MessageBox.Show(this, ex.InnerException?.Message ?? ex.Message, MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Stop);

                AppState.WriteError(ex);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Stop);

                AppState.WriteError(ex);
            }
        }
    }

    private void ScanRows(IEnumerable rows)
    {
        this.StartLongAction();

        this.SuspendLayout();

        var episodes = new List<EpisodeInfo>();

        try
        {
            foreach (DataGridViewRow row in rows)
            {
                var episode = (EpisodeInfo)row.Tag;

                episode.CastList = new List<CastInfo>();
                episode.CrewList = new List<CrewInfo>();
                episode.CastMatches = new List<CastMatch>();
                episode.CrewMatches = new List<KeyValuePair<CreditTypeMatch, List<CrewMatch>>>();
                episode.SoundtrackMatches = new Dictionary<string, List<SoundtrackMatch>>();

                episodes.Add(episode);
            }

            episodes.Sort(CompareEpisodes);

            try
            {
                this.StartProgress(episodes.Count, Color.LightBlue);

                foreach (var episode in episodes)
                {
                    this.ParseIMDb(episode);

                    this.SetProgress();
                }
            }
            finally
            {
                this.EndProgress();
            }
        }
        finally
        {
            AppState.FlushPersonCache();

            this.EndLongAction();
        }

        using var castForm = new EpisodeForm(episodes);
        castForm.ShowDialog(this);
    }

    internal void ParseIMDb(EpisodeInfo episode)
    {
        var defaultValues = this.GetDefaultValues();

        ParseCastAndCrew(episode.Link
            , true
            , true
            , true
            , true
            , ref episode.CastMatches
            , ref episode.CastList
            , ref episode.CrewMatches
            , ref episode.CrewList
            , ref episode.SoundtrackMatches);

        _suppressProgress = true;

        try
        {
            this.ProcessLines(episode.CastList, episode.CastMatches, episode.CrewList, episode.CrewMatches, episode.SoundtrackMatches, defaultValues);
        }
        finally
        {
            _suppressProgress = false;
        }
    }

    private DefaultValues GetDefaultValues() => DefaultValues.GetFromProgramSettings();

    private static int CompareEpisodes(EpisodeInfo left, EpisodeInfo right)
    {
        var compare = left.SeasonNumber.PadLeft(3, '0').CompareTo(right.SeasonNumber.PadLeft(3, '0'));

        if (compare == 0)
        {
            compare = left.EpisodeNumber.PadLeft(5, '0').CompareTo(right.EpisodeNumber.PadLeft(5, '0'));
        }

        return compare;
    }

    private void OnCloseButtonClick(object sender, EventArgs e) => this.Close();

    private void OnSettingsToolStripMenuItemClick(object sender, EventArgs e)
    {
        using var settingsForm = new SettingsForm(true, true);
        settingsForm.SetValues(AppState.Settings.SettingsForm.Left, AppState.Settings.SettingsForm.Top, AppState.DefaultValues);

        if (settingsForm.ShowDialog(this) == DialogResult.OK)
        {
            _settingsHaveChanged = true;
        }

        settingsForm.GetValues(out AppState.Settings.SettingsForm.Left, out AppState.Settings.SettingsForm.Top);
    }

    private void OnScanAllEpisodesButtonClick(object sender, EventArgs e)
    {
        try
        {
            this.ScanRows(DataGridView.Rows);
        }
        catch (AggregateException ex)
        {
            MessageBox.Show(this, ex.InnerException?.Message ?? ex.Message, MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Stop);

            AppState.WriteError(ex);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, MessageBoxTexts.ErrorHeader, MessageBoxButtons.OK, MessageBoxIcon.Stop);

            AppState.WriteError(ex);
        }
    }
}