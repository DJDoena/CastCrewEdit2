namespace DoenaSoft.DVDProfiler.CastCrewEdit2
{
    using System;

    [Serializable]
    public class BaseForm
    {
        public int Top = 50;

        public int Left = 50;
    }

    [Serializable]
    public class SizableForm : BaseForm
    {
        public int Height = 500;

        public int Width = 900;

        public SavedWindowState WindowState = SavedWindowState.Normal;

        public WindowBounds RestoreBounds;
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
}