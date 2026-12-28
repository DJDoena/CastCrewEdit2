using DoenaSoft.DVDProfiler.CastCrewEdit2.Forms.Grid;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Services;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Resources;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Forms;

[ComVisible(true)]
public class CastCrewEdit2ParseBaseForm : CastCrewEdit2BaseForm
{
    protected static readonly Log _log;

    private static readonly List<MessageEntry> _messageQueue;

    private readonly static object _messageQueueLock;

    internal static bool FirstRunGetHeadShots
    {
        get => IMDbParser.SessionData.FirstRunGetHeadShots;
        set => IMDbParser.SessionData.FirstRunGetHeadShots = value;
    }

    static CastCrewEdit2ParseBaseForm()
    {
        _messageQueueLock = new object();

        _log = new Log();

        _messageQueue = new List<MessageEntry>();

        FirstRunGetHeadShots = true;
    }

    protected static bool ItsMe => Environment.UserName == "djdoe";

    protected static bool HasAgreed
    {
        get => ItsMe || _hasAgreed;
        set => _hasAgreed = value;
    }

    protected static void AddMessage(MessageEntry entry)
    {
        lock (_messageQueueLock)
        {
            _messageQueue.Add(entry);
        }
    }

    protected void OnBirthYearsInLocalCacheLabelLinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        this.Cursor = Cursors.WaitCursor;

        var persons = new PersonInfo[IMDbParser.PersonHash.Keys.Count];

        IMDbParser.PersonHash.Keys.CopyTo(persons, 0);

        this.ShowCache(new List<PersonInfo>(persons), "Local Birth Year Cache");
    }

    protected void OnPersonsInLocalCacheLabelLinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        this.Cursor = Cursors.WaitCursor;

        var persons = new PersonInfo[AppState.PersonCacheCount];

        AppState.CastCache.Values.CopyTo(persons, 0);
        AppState.CrewCache.Values.CopyTo(persons, AppState.CastCache.Values.Count);

        this.ShowCache(new List<PersonInfo>(persons), "Local Person Cache");
    }

    protected string GenerateCastXml(DataGridView castDataGridView, string title, bool showMessageBox, WebBrowser logWebBrowser)
    {
        if (!HasAgreed)
        {
            if (MessageBox.Show(this, MessageBoxTexts.DontContributeIMDbData, MessageBoxTexts.DontContributeIMDbDataHeader, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            {
                return null;
            }
        }

        HasAgreed = true;

        var xml = castDataGridView.CopyCastToClipboard(title
            , _log
            , AppState.DefaultValues.UseFakeBirthYears
            , AppState.DefaultValues.DisableDuplicatesMessageBox
            , AddMessage
            , false);

        _log.Show(logWebBrowser);

        this.ProcessMessageQueue();

        if (showMessageBox && !AppState.DefaultValues.DisableCopyingSuccessfulMessageBox)
        {
            MessageBox.Show(this, MessageBoxTexts.CastDataCopySuccessful, MessageBoxTexts.DataCopySuccessfulHeader, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        return xml;
    }

    protected string GenerateCrewXml(DataGridView crewDataGridView, string title, bool showMessageBox, WebBrowser logWebBrowser)
    {
        if (!HasAgreed)
        {
            if (MessageBox.Show(this, MessageBoxTexts.DontContributeIMDbData, MessageBoxTexts.DontContributeIMDbDataHeader, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            {
                return null;
            }
        }

        HasAgreed = true;

        var xml = crewDataGridView.CopyCrewToClipboard(title
            , _log
            , AppState.DefaultValues.UseFakeBirthYears
            , AppState.DefaultValues.DisableDuplicatesMessageBox
            , AddMessage
            , false);

        _log.Show(logWebBrowser);

        this.ProcessMessageQueue();

        if (showMessageBox && !AppState.DefaultValues.DisableCopyingSuccessfulMessageBox)
        {
            MessageBox.Show(this, MessageBoxTexts.CrewDataCopySuccessful, MessageBoxTexts.DataCopySuccessfulHeader, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        return xml;
    }

    private void ShowCache(List<PersonInfo> persons, string cacheName)
    {
        persons.Sort(ComparePersonInfos);

        this.Cursor = Cursors.Default;

        using var form = new CacheForm(persons, cacheName);
        form.ShowDialog(this);
    }

    private static int ComparePersonInfos(PersonInfo left, PersonInfo right)
    {
        var compare = left.LastName.CompareTo(right.LastName);

        if (compare != 0)
        {
            return compare;
        }

        compare = left.FirstName.CompareTo(right.FirstName);

        if (compare != 0)
        {
            return compare;
        }

        compare = left.MiddleName.CompareTo(right.MiddleName);

        if (compare != 0)
        {
            return compare;
        }

        if (left.BirthYearWasRetrieved && !string.IsNullOrEmpty(left.BirthYear))
        {
            compare = left.BirthYear.CompareTo(right.BirthYear);
        }
        else
        {
            compare = string.Empty.CompareTo(right.BirthYear);
        }

        if (compare != 0)
        {
            return compare;
        }

        if (!string.IsNullOrEmpty(left.FakeBirthYear))
        {
            compare = left.FakeBirthYear.CompareTo(right.FakeBirthYear);
        }
        else
        {
            compare = string.Empty.CompareTo(right.FakeBirthYear);
        }

        return compare;
    }

    protected void OnDataGridViewCellContentClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
        {
            return;
        }

        var grid = (DataGridView)sender;

        var columnName = grid.Columns[e.ColumnIndex].Name;

        if (columnName == ColumnNames.Link)
        {
            var row = grid.Rows[e.RowIndex];

            if (row.Cells[ColumnNames.FirstName].Value.ToString() == FirstNames.Title
                || row.Cells[ColumnNames.FirstName].Value.ToString() == FirstNames.Divider)
            {
                Process.Start(IMDbParser.TitleUrl + row.Cells[ColumnNames.Link].Value.ToString());
            }
            else
            {
                Process.Start(PersonLinkParser.PersonUrl + row.Cells[ColumnNames.Link].Value.ToString());
            }
        }
        else if (columnName == ColumnNames.MoveUp)
        {
            var row = grid.Rows[e.RowIndex];

            if (row.IsButtonEnabled(ColumnNames.MoveUp))
            {
                this.MoveRow((CastInfo)row.Tag, true);
            }
        }
        else if (columnName == ColumnNames.MoveDown)
        {
            var row = grid.Rows[e.RowIndex];

            if (row.IsButtonEnabled(ColumnNames.MoveDown))
            {
                this.MoveRow((CastInfo)row.Tag, false);
            }
        }
        else if (columnName == ColumnNames.RemoveRow)
        {
            var row = grid.Rows[e.RowIndex];

            if (row.IsButtonEnabled(ColumnNames.RemoveRow))
            {
                this.RemoveRow((CastInfo)(row.Tag));
            }
        }
    }

    protected virtual void MoveRow(CastInfo castMember, bool up)
    {
        //abstract method but class can't be actract ore else the Form Designer will fail
    }

    protected virtual void RemoveRow(CastInfo castMember)
    {
        //abstract method but class can't be actract ore else the Form Designer will fail
    }

    protected static int FindIndexOfCastMember(List<CastInfo> castList, CastInfo castMember)
    {
        var indexOf = -1;

        for (var i = 0; i < castList.Count; i++)
        {
            if (castList[i].Identifier == castMember.Identifier)
            {
                indexOf = i;

                break;
            }
        }

        return indexOf;
    }

    protected void UpdateUI(List<CastInfo> castList, List<CrewInfo> crewList, DataGridView movieCastDataGridView, DataGridView movieCrewDataGridView, bool parseCast, bool parseCrew, string filmLink, string filmName)
    {
        #region Update Cast UI

        if (parseCast)
        {
            if (AppState.Settings.DefaultValues.NeverUpdatePersonName)
            {
                foreach (var castMember in castList)
                {
                    if (castMember.FirstName == FirstNames.Title)
                    {
                        continue;
                    }

                    if (AppState.CastCache.ContainsKey(castMember.PersonLink))
                    {
                        var other = AppState.CastCache[castMember.PersonLink];

                        castMember.FirstName = other.FirstName;
                        castMember.MiddleName = other.MiddleName;
                        castMember.LastName = other.LastName;
                    }
                }
            }

            movieCastDataGridView.FillCastRows(castList
                , false
                , false);

            foreach (var castMember in castList)
            {
                if (castMember.FirstName == FirstNames.Title)
                {
                    continue;
                }

                if (AppState.CastCache.ContainsKey(castMember.PersonLink))
                {
                    var other = AppState.CastCache[castMember.PersonLink];

                    other.AddFilmInfo(filmLink, filmName);

                    castMember.FilmInfoList = other.FilmInfoList;

                    if (castMember.FirstName != other.FirstName
                        || castMember.MiddleName != other.MiddleName
                        || castMember.LastName != other.LastName)
                    {
                        var piwby = new PersonInfoWithoutBirthYear(other);

                        var messageText = string.Format(MessageBoxTexts.CommonCastNameHasChanged
                            , other.FormatPersonNameWithoutMarkers(), other.FormatPersonNameWithMarkers()
                            , castMember.FormatPersonNameWithMarkers(), castMember.PersonLink);

                        var logText = string.Format(MessageBoxTexts.CommonCastNameHasChanged
                            , other.FormatPersonNameWithoutMarkers()
                            , other.FormatPersonNameWithMarkersAsHtml(new[] { castMember })
                            , castMember.FormatPersonNameWithMarkersAsHtml(new[] { other })
                            , castMember.CreatePersonLinkHtml());

                        _log.AppendParagraph(logText);

                        AddMessage(new MessageEntry(messageText
                            , MessageBoxTexts.WarningHeader
                            , MessageSeverity.Warning));

                        ReorganizePossibleDuplicatesCache(castMember, piwby);

                        other.FirstName = castMember.FirstName;
                        other.MiddleName = castMember.MiddleName;
                        other.LastName = castMember.LastName;
                    }
                }
                else
                {
                    castMember.AddFilmInfo(filmLink, filmName);

                    AppState.CastCache.Add(castMember.PersonLink, new PersonInfo(castMember)
                    {
                        LastLinkCheck = DateTime.UtcNow,
                    });
                }

                AddPossibleDuplicate(castMember);
            }
        }

        #endregion

        #region Update Crew UI

        if (parseCrew)
        {
            if (AppState.Settings.DefaultValues.NeverUpdatePersonName)
            {
                foreach (var crewMember in crewList)
                {
                    if (crewMember.FirstName == FirstNames.Title
                        || crewMember.FirstName == FirstNames.Divider
                        || crewMember.FirstName == FirstNames.GroupDividerStart
                        || crewMember.FirstName == FirstNames.GroupDividerEnd)
                    {
                        continue;
                    }

                    if (AppState.CrewCache.ContainsKey(crewMember.PersonLink))
                    {
                        var other = AppState.CrewCache[crewMember.PersonLink];

                        crewMember.FirstName = other.FirstName;
                        crewMember.MiddleName = other.MiddleName;
                        crewMember.LastName = other.LastName;
                    }
                }
            }

            movieCrewDataGridView.FillCrewRows(crewList);

            foreach (var crewMember in crewList)
            {
                if (crewMember.FirstName == FirstNames.Title
                    || crewMember.FirstName == FirstNames.Divider
                    || crewMember.FirstName == FirstNames.GroupDividerStart
                    || crewMember.FirstName == FirstNames.GroupDividerEnd)
                {
                    continue;
                }

                if (AppState.CrewCache.ContainsKey(crewMember.PersonLink))
                {
                    var other = AppState.CrewCache[crewMember.PersonLink];

                    other.AddFilmInfo(filmLink, filmName);

                    crewMember.FilmInfoList = other.FilmInfoList;

                    if (crewMember.FirstName != other.FirstName
                        || crewMember.MiddleName != other.MiddleName
                        || crewMember.LastName != other.LastName)
                    {
                        var piwby = new PersonInfoWithoutBirthYear(other);

                        var messageText = string.Format(MessageBoxTexts.CommonCrewNameHasChanged
                            , other.FormatPersonNameWithoutMarkers(), other.FormatPersonNameWithMarkers()
                            , crewMember.FormatPersonNameWithMarkers(), crewMember.PersonLink);

                        var logText = string.Format(MessageBoxTexts.CommonCrewNameHasChanged
                            , other.FormatPersonNameWithoutMarkers()
                            , other.FormatPersonNameWithMarkersAsHtml(new[] { crewMember })
                            , crewMember.FormatPersonNameWithMarkersAsHtml(new[] { other })
                            , crewMember.CreatePersonLinkHtml());

                        _log.AppendParagraph(logText);

                        AddMessage(new MessageEntry(messageText
                            , MessageBoxTexts.WarningHeader
                            , MessageSeverity.Warning));

                        ReorganizePossibleDuplicatesCache(crewMember, piwby);

                        other.FirstName = crewMember.FirstName;
                        other.MiddleName = crewMember.MiddleName;
                        other.LastName = crewMember.LastName;
                    }
                }
                else
                {
                    crewMember.AddFilmInfo(filmLink, filmName);

                    AppState.CrewCache.Add(crewMember.PersonLink, new PersonInfo(crewMember)
                    {
                        LastLinkCheck = DateTime.UtcNow,
                    });
                }

                AddPossibleDuplicate(crewMember);
            }
        }

        #endregion
    }

    private static void AddPossibleDuplicate(CastInfo personInfo)
    {
        var piwby = new PersonInfoWithoutBirthYear(personInfo);

        if (AppState.PossibleCastDuplicateCache.ContainsKey(piwby))
        {
            var list = AppState.PossibleCastDuplicateCache[piwby];

            if (!list.Contains(personInfo))
            {
                list.Add(personInfo);
            }
        }
        else
        {
            var list = new List<PersonInfo>(1)
            {
                personInfo,
            };

            AppState.PossibleCastDuplicateCache.Add(piwby, list);
        }
    }

    private static void AddPossibleDuplicate(CrewInfo personInfo)
    {
        var piwby = new PersonInfoWithoutBirthYear(personInfo);

        if (AppState.PossibleCrewDuplicateCache.ContainsKey(piwby))
        {
            var list = AppState.PossibleCrewDuplicateCache[piwby];

            if (!list.Contains(personInfo))
            {
                list.Add(personInfo);
            }
        }
        else
        {
            var list = new List<PersonInfo>(1)
            {
                personInfo,
            };

            AppState.PossibleCrewDuplicateCache.Add(piwby, list);
        }
    }

    private static void ReorganizePossibleDuplicatesCache(CastInfo personInfo, PersonInfoWithoutBirthYear piwby)
    {
        if (AppState.PossibleCastDuplicateCache[piwby].Count == 1)
        {
            AppState.PossibleCastDuplicateCache.Remove(piwby);
        }
        else
        {
            var list = AppState.PossibleCastDuplicateCache[piwby];

            list.Remove(personInfo);
        }
    }

    private static void ReorganizePossibleDuplicatesCache(CrewInfo personInfo, PersonInfoWithoutBirthYear piwby)
    {
        if (AppState.PossibleCrewDuplicateCache[piwby].Count == 1)
        {
            AppState.PossibleCrewDuplicateCache.Remove(piwby);
        }
        else
        {
            var list = AppState.PossibleCrewDuplicateCache[piwby];

            list.Remove(personInfo);
        }
    }

    private void GetHeadshots(DataGridView castDataGridView, DataGridView crewDataGridView, string headshotButtonText)
    {
        var progressMax = 0;

        if (AppState.DefaultValues.GetCastHeadShots)
        {
            progressMax += castDataGridView.RowCount;
        }

        if (AppState.DefaultValues.GetCrewHeadShots)
        {
            progressMax += crewDataGridView.RowCount;
        }

        this.StartProgress(progressMax, Color.LightGreen);

        try
        {
            this.GetHeadshots(1, castDataGridView, crewDataGridView, headshotButtonText);
        }
        finally
        {
            this.EndProgress();
        }
    }

    private void GetHeadshots(int counter, DataGridView castDataGridView, DataGridView crewDataGridView, string headshotButtonText)
    {
        try
        {
            this.RestartProgress();

            if (AppState.DefaultValues.GetCastHeadShots)
            {
                castDataGridView.GetHeadshots(AppState.DefaultValues
                    , true
                    , AddMessage
                    , this.SetProgress);
            }

            if (AppState.DefaultValues.GetCrewHeadShots)
            {
                crewDataGridView.GetHeadshots(AppState.DefaultValues
                    , false
                    , AddMessage
                    , this.SetProgress);
            }

            if (AppState.DefaultValues.AutoCopyHeadShots)
            {
                if (!HeadshotFileService.CopyToCreditPhotosFolder(AppState.RootPath
                    , AppState.DefaultValues.CreditPhotosFolder
                    , AppState.DefaultValues.OverwriteExistingImages))
                {
                    MessageBox.Show(this, MessageBoxTexts.HeadShotsTargetDirectoryInvalid, MessageBoxTexts.HeadShotsTargetDirectoryInvalidHeader, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }

            if (!AppState.DefaultValues.DisableParsingCompleteMessageBoxForGetHeadshots)
            {
                this.ProcessMessageQueue();

                MessageBox.Show(this, MessageBoxTexts.ParsingComplete, MessageBoxTexts.ParsingComplete, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (WebException webEx)
        {
            if (!WebSiteReader.PageNotFound(webEx))
            {
                counter++;

                if (counter >= 5)
                {
                    MessageBox.Show(this, string.Format(MessageBoxTexts.Error503, headshotButtonText), MessageBoxTexts.WarningHeader, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    AppState.WriteError(webEx);
                }
                else
                {
                    Thread.Sleep(5000);

                    this.GetHeadshots(counter, castDataGridView, crewDataGridView, headshotButtonText);
                }
            }
            else
            {
                throw;
            }
        }
    }

    protected void ProcessMessageQueue()
    {
        lock (_messageQueueLock)
        {
            var dict = new Dictionary<MessageEntry, bool>(_messageQueue.Count);

            foreach (var entry in _messageQueue)
            {
                dict[entry] = true;
            }

            foreach (var entry in dict.Keys)
            {
                entry.Show(this);
            }

            if (_messageQueue.Count > 0)
            {
                _log.AppendParagraph("<hr/>");
            }

            _messageQueue.Clear();
        }
    }

    protected void GetHeadshots(DataGridView castDataGridView, DataGridView crewDataGridView, Button getHeadshotButton)
    {
        this.StartLongAction();

        try
        {
            HeadshotFileService.PrepareImageFolders(AppState.RootPath, FirstRunGetHeadShots || !AppState.DefaultValues.StoreHeadshotsPerSession);

            this.GetHeadshots(castDataGridView, crewDataGridView, getHeadshotButton.Text);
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
        finally
        {
            FirstRunGetHeadShots = false;

            this.EndLongAction();
        }
    }

    protected void GetBirthYears(bool parseHeadshotsFollows
        , DataGridView castDataGridView
        , DataGridView crewDataGridView
        , LinkLabel birthYearsInLocalCacheLabel
        , Button getBirthYearsButton
        , WebBrowser logWebBrowser)
    {
        this.StartLongAction();

        try
        {
            this.GetBirthYears(parseHeadshotsFollows, castDataGridView, crewDataGridView, getBirthYearsButton.Text, logWebBrowser);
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
        finally
        {
            AppState.FlushPersonCache();

            birthYearsInLocalCacheLabel.Text = IMDbParser.PersonHashCount;

            this.EndLongAction();
        }
    }

    protected static bool CtrlCWasPressed(KeyEventArgs e) => e.Modifiers == Keys.Control && e.KeyCode == Keys.C;

    protected static bool CtrlSWasPressed(KeyEventArgs e) => e.Modifiers == Keys.Control && e.KeyCode == Keys.S;

    private void GetBirthYears(bool parseHeadshotsFollows, DataGridView castDataGridView, DataGridView crewDataGridView, string getBirthYearsButtonText, WebBrowser logWebBrowser)
    {
        var progressMax = castDataGridView.RowCount;

        progressMax += crewDataGridView.RowCount;

        this.StartProgress(progressMax, Color.LightCoral);

        try
        {
            this.GetBirthYears(1, parseHeadshotsFollows, castDataGridView, crewDataGridView, getBirthYearsButtonText, logWebBrowser);
        }
        finally
        {
            this.EndProgress();
        }
    }

    private void GetBirthYears(int counter, bool parseHeadshotsFollows, DataGridView castDataGridView, DataGridView crewDataGridView, string getBirthYearsButtonText, WebBrowser logWebBrowser)
    {
        try
        {
            this.RestartProgress();

            castDataGridView.GetBirthYears(AppState.CastCache
                , AppState.DefaultValues
                , _log
                , true
                , AddMessage
                , this.SetProgress);

            crewDataGridView.GetBirthYears(AppState.CrewCache
                , AppState.DefaultValues
                , _log
                , false
                , AddMessage
                , this.SetProgress);

            if (_log.Length > 0)
            {
                _log.Show(logWebBrowser);
            }

            if (!AppState.DefaultValues.DisableParsingCompleteMessageBoxForGetBirthYears && !parseHeadshotsFollows)
            {
                this.ProcessMessageQueue();

                MessageBox.Show(this, MessageBoxTexts.ParsingComplete, MessageBoxTexts.ParsingComplete, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (WebException webEx)
        {
            if (!WebSiteReader.PageNotFound(webEx))
            {
                counter++;

                if (counter >= 5)
                {
                    MessageBox.Show(this, string.Format(MessageBoxTexts.Error503, getBirthYearsButtonText), MessageBoxTexts.WarningHeader, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    AppState.WriteError(webEx);
                }
                else
                {
                    Thread.Sleep(5000);

                    this.GetBirthYears(counter, parseHeadshotsFollows, castDataGridView, crewDataGridView, getBirthYearsButtonText, logWebBrowser);
                }
            }
            else
            {
                throw;
            }
        }
    }
}