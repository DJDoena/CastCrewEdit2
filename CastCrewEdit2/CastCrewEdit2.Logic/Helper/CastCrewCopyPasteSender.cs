namespace DoenaSoft.DVDProfiler.CastCrewEdit2.Helper;

using DoenaSoft.DVDProfiler.CastCrewCopyPaste;
using Resources;
using System;
using System.Net.Http;
using System.Net.Sockets;
using System.ServiceModel;
using System.Threading.Tasks;

internal static class CastCrewCopyPasteSender
{
    private static HttpClient _httpClient;

    private static HttpClient HttpClient
    {
        get
        {
            if (_httpClient == null)
            {
                _httpClient = new HttpClient();
            }

            return _httpClient;
        }
    }

    internal static Task Send(string xml, Action<MessageEntry> report)
    {
        if (string.IsNullOrWhiteSpace(xml))
        {
            return Task.CompletedTask;
        }

        TrySend(xml, report);

        return Task.CompletedTask;
    }

    private static void TrySend(string xml, Action<MessageEntry> report)
    {
        try
        {
            ExecuteSend(xml);
        }
        catch (Exception ex)
        {
            report(CreateFailureMessage(ex));
        }
    }

    internal static MessageEntry CreateFailureMessage(Exception ex)
    {
        while (ex.InnerException != null)
        {
            ex = ex.InnerException;
        }

        var message = ex is SocketException socketEx && socketEx.SocketErrorCode == SocketError.ConnectionRefused
            ? MessageBoxTexts.CastCrewCopyPasteUnreachable
            : ex.Message;

        var result = new MessageEntry(message
            , MessageBoxTexts.CastCrewCopyPasteUnreachableHeader
            , MessageSeverity.Warning);
        return result;
    }

    private static void ExecuteSend(string xml)
    {
        var binding = new NetTcpBinding();

        binding.Security.Mode = SecurityMode.None;

        var channel = new ChannelFactory<ICastCrewReceiver>(binding, new EndpointAddress(CastCrewReceiverServiceContract.TcpAddress));

        var serviceClient = channel.CreateChannel();

        var response = serviceClient.Receive(xml);

        if (response != "OK")
        {
            throw new Exception(response);
        }

        (serviceClient as IDisposable)?.Dispose();
    }
}