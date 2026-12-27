using System.IO;
using System.Net;

namespace DoenaSoft.DVDProfiler.CastCrewEdit2.UnitTests;

internal class MockWebResponse : WebResponse
{
    private string FileName { get; set; }

    private Stream FileStream { get; set; }

    public MockWebResponse(string fileName)
    {
        this.FileName = fileName;
    }

    public override void Close()
    {
        if (this.FileStream != null)
        {
            this.FileStream.Close();
            this.FileStream.Dispose();
            this.FileStream = null;
        }
    }

    public override Stream GetResponseStream()
    {
        if (this.FileStream != null)
        {
            this.Close();
        }

        this.FileStream = new FileStream(this.FileName, FileMode.Open, FileAccess.Read, FileShare.Read);

        return (this.FileStream);
    }
}