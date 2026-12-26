using System.Net.Sockets;

namespace SnmpSimulator.Core;

public enum UdpOperation { Receive, Send }

// Decides which socket errors affect only one datagram (tolerated) and which end the session.
// Anything not listed is fatal: an unknown socket state must not keep running silently.
public static class UdpErrorPolicy
{
    // Each queued ConnectionReset is a separate past event, so a burst must drain without delay;
    // only an error that keeps repeating far beyond any plausible burst is throttled.
    public const int BackoffThreshold = 1024;
    public static readonly TimeSpan InitialBackoff = TimeSpan.FromMilliseconds(1);
    public static readonly TimeSpan MaxBackoff = TimeSpan.FromMilliseconds(100);

    // Windows control code that stops reporting ICMP port unreachable as ConnectionReset on receive.
    public const int SioUdpConnReset = unchecked((int)0x9800000C);

    private static readonly HashSet<SocketError> ReceiveTolerated =
        [SocketError.ConnectionReset, SocketError.NetworkReset, SocketError.MessageSize];

    private static readonly HashSet<SocketError> SendTolerated =
    [
        SocketError.ConnectionReset, SocketError.ConnectionRefused, SocketError.HostUnreachable,
        SocketError.HostDown, SocketError.NetworkUnreachable, SocketError.NetworkDown,
        SocketError.NoBufferSpaceAvailable
    ];

    public static bool IsTolerated(UdpOperation operation, SocketError error) =>
        (operation == UdpOperation.Receive ? ReceiveTolerated : SendTolerated).Contains(error);

    // Delay before the next receive after consecutive tolerated receive errors; zero below the threshold.
    public static TimeSpan ReceiveBackoff(int consecutiveErrors)
    {
        if (consecutiveErrors <= BackoffThreshold) return TimeSpan.Zero;
        var exponent = Math.Min(consecutiveErrors - BackoffThreshold - 1, 10);
        var delay = InitialBackoff * (1 << exponent);
        return delay < MaxBackoff ? delay : MaxBackoff;
    }
}
