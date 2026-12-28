using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;
using DoenaSoft.DVDProfiler.CastCrewEdit2.Helper.Parser;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests;

/// <summary>Part C5: the web site reader uses a browser hook instead of opening a form itself; the log writes a file instead of driving a browser control.</summary>
[TestClass]
public class BrowserFallbackAndLogTests
{
    private const string BrowserHtml = "<html>from browser</html>";

    private string _url;

    private bool _useBrowserWindow;

    private Func<string, string> _browserFallback;

    private List<string> _requestedUrls;

    [TestInitialize]
    public void TestInitialize()
    {
        _url = "https://example.invalid/cce2-test/" + Guid.NewGuid().ToString("N");

        _useBrowserWindow = AppState.DefaultValues.UseBrowserWindowForDownload;

        _browserFallback = WebSiteReader.BrowserFallback;

        _requestedUrls = [];
    }

    [TestCleanup]
    public void TestCleanup()
    {
        AppState.DefaultValues.UseBrowserWindowForDownload = _useBrowserWindow;

        WebSiteReader.BrowserFallback = _browserFallback;

        WebSiteReader.WebResponses.Remove(_url);

        IMDbParser.SessionData.WebSites.Remove(_url);

        File.Delete(GetCacheFileName(_url));
    }

    [TestMethod]
    public void BrowserFallback_IsWiredByProgram()
        => Assert.IsNotNull(WebSiteReader.BrowserFallback);

    [TestMethod]
    public void GetWebSite_WithBrowserWindow_UsesBrowserFallback()
    {
        AppState.DefaultValues.UseBrowserWindowForDownload = true;

        WebSiteReader.BrowserFallback = this.ReadFromFakeBrowser(BrowserHtml);

        var webSite = WebSiteReader.GetWebSite(_url);

        Assert.AreEqual(BrowserHtml, webSite);
        CollectionAssert.AreEqual(new[] { _url }, _requestedUrls);
    }

    [TestMethod]
    public void GetWebSite_WithoutBrowserWindow_DoesNotUseBrowserFallback()
    {
        AppState.DefaultValues.UseBrowserWindowForDownload = false;

        WebSiteReader.BrowserFallback = this.ReadFromFakeBrowser(BrowserHtml);

        var webSite = this.GetWebSiteWithWebResponse("<html>from web response</html>");

        Assert.AreEqual("<html>from web response</html>", webSite);
        Assert.AreEqual(0, _requestedUrls.Count);
    }

    [TestMethod]
    public void GetWebSite_BrowserReturnsNothing_FallsBackToWebResponse()
    {
        AppState.DefaultValues.UseBrowserWindowForDownload = true;

        WebSiteReader.BrowserFallback = this.ReadFromFakeBrowser(null);

        var webSite = this.GetWebSiteWithWebResponse("<html>from web response</html>");

        Assert.AreEqual("<html>from web response</html>", webSite);
        Assert.AreEqual(1, _requestedUrls.Count);
    }

    [TestMethod]
    public void GetWebSite_BrowserThrows_FallsBackToWebResponse()
    {
        AppState.DefaultValues.UseBrowserWindowForDownload = true;

        WebSiteReader.BrowserFallback = url => throw new InvalidOperationException("browser failed");

        var webSite = this.GetWebSiteWithWebResponse("<html>from web response</html>");

        Assert.AreEqual("<html>from web response</html>", webSite);
    }

    [TestMethod]
    public void Log_WriteToFile_WritesHtmlToTempFile_AndReturnsPath()
    {
        var log = new Log();

        log.AppendParagraph("first" + Environment.NewLine + "second");

        var file = log.WriteToFile();

        Assert.AreEqual(Path.Combine(Path.GetTempPath(), "cce2log.html"), file);
        Assert.AreEqual(log.ToString(), File.ReadAllText(file));
        StringAssert.Contains(File.ReadAllText(file), "first<br/>");
    }

    private Func<string, string> ReadFromFakeBrowser(string html)
        => url =>
        {
            _requestedUrls.Add(url);

            return html;
        };

    private string GetWebSiteWithWebResponse(string html)
    {
        var responseFile = Path.GetTempFileName();

        try
        {
            File.WriteAllText(responseFile, html);

            WebSiteReader.WebResponses[_url] = new MockWebResponse(responseFile);

            var result = WebSiteReader.GetWebSite(_url);
            return result;
        }
        finally
        {
            File.Delete(responseFile);
        }
    }

    private static string GetCacheFileName(string url)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            url = url.Replace(c, '_');
        }

        var result = Path.Combine(Path.GetTempPath(), $"{url}.cce2");
        return result;
    }
}
