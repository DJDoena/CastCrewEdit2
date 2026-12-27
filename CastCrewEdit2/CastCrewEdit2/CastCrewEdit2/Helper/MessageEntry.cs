namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;

public sealed class MessageEntry
{
    public readonly string Message;

    public readonly string Header;

    public readonly MessageSeverity Severity;

    private readonly int _hashCode;

    public MessageEntry(string message
        , string header
        , MessageSeverity severity)
    {
        Message = message;

        Header = header;

        Severity = severity;

        _hashCode = Message.GetHashCode() ^ Header.GetHashCode() ^ Severity.GetHashCode();
    }

    public override int GetHashCode() => _hashCode;

    public override bool Equals(object obj)
    {
        if (!(obj is MessageEntry other))
        {
            return false;
        }

        var result = Message == other.Message
            && Header == other.Header
            && Severity == other.Severity;

        return result;
    }
}