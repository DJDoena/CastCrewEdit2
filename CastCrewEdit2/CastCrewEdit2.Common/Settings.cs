namespace DoenaSoft.DVDProfiler.CastCrewEdit2;

using System;

[Serializable]
public class BaseForm
{
    public int Top;

    public int Left;

    public BaseForm()
    {
        this.Top = 50;

        this.Left = 50;
    }
}

[Serializable]
public class SizableForm : BaseForm
{
    public int Height;

    public int Width;

    public SavedWindowState WindowState;

    public WindowBounds RestoreBounds;

    public SizableForm()
    {
        this.Height = 500;

        this.Width = 900;

        this.WindowState = SavedWindowState.Normal;
    }
}

/// <summary>
/// Same names and values as <c>System.Windows.Forms.FormWindowState</c>, so the settings XML is unchanged.
/// </summary>
public enum SavedWindowState
{
    Normal = 0,
    Minimized = 1,
    Maximized = 2,
}

/// <summary>
/// Window position and size. Serializes to the same <c>X</c>/<c>Y</c>/<c>Width</c>/<c>Height</c> elements as <c>System.Drawing.Rectangle</c>.
/// </summary>
[Serializable]
public struct WindowBounds
{
    public int X;

    public int Y;

    public int Width;

    public int Height;
}