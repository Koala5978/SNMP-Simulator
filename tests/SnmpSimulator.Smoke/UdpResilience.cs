using System.Formats.Asn1;
using System.Net;
using System.Net.Sockets;
using System.Text;
using SnmpSimulator.Core;

// v0.1.2: a single packet's send/receive failure must not stop the listener.
internal static class UdpResilience
{
    private const string NameOid = "1.3.6.1.2.1.1.5.0";

    public static async Task RunAsync(DeviceProfile profile, Action<bool, string> check)
    {
        Policy(check);
        await ServeAsync(new SnmpAgent(profile), "", check);
        if (OperatingSystem.IsWindows())
            // Second layer: with Windows reset reporting left on, the receive loop must tolerate ConnectionReset itself.
            await ServeAsync(new SnmpAgent(profile) { SuppressConnectionReset = false }, " [reset reporting on]", check);
        else
            Console.WriteLine("NOT RUN: ConnectionReset receive-path test requires Windows (enforced by Windows CI).");
    }

    private static void Policy(Action<bool, string> check)
    {
        foreach (var e in new[] { SocketError.ConnectionReset, SocketError.NetworkReset, SocketError.MessageSize })
            check(UdpErrorPolicy.IsTolerated(UdpOperation.Receive, e), $"receive tolerates {e}");
        foreach (var e in new[] { SocketError.ConnectionReset, SocketError.ConnectionRefused, SocketError.HostUnreachable,
            SocketError.HostDown, SocketError.NetworkUnreachable, SocketError.NetworkDown, SocketError.NoBufferSpaceAvailable })
            check(UdpErrorPolicy.IsTolerated(UdpOperation.Send, e), $"send tolerates {e}");
        foreach (var e in new[] { SocketError.AccessDenied, SocketError.AddressNotAvailable, SocketError.NotSocket,
            SocketError.InvalidArgument, SocketError.Shutdown, SocketError.SocketError })
            check(!UdpErrorPolicy.IsTolerated(UdpOperation.Receive, e) && !UdpErrorPolicy.IsTolerated(UdpOperation.Send, e), $"{e} is fatal");
        check(!UdpErrorPolicy.IsTolerated(UdpOperation.Receive, SocketError.HostUnreachable), "receive and send lists are separate");
        check(Enumerable.Range(0, UdpErrorPolicy.BackoffThreshold + 1).All(n => UdpErrorPolicy.ReceiveBackoff(n) == TimeSpan.Zero), "no backoff up to threshold");
        var t = UdpErrorPolicy.BackoffThreshold;
        check(t >= 500, "a burst of hundreds of queued resets drains without delay");
        check(UdpErrorPolicy.ReceiveBackoff(t + 1) == TimeSpan.FromMilliseconds(1) && UdpErrorPolicy.ReceiveBackoff(t + 2) == TimeSpan.FromMilliseconds(2)
            && UdpErrorPolicy.ReceiveBackoff(t + 7) == TimeSpan.FromMilliseconds(64), "backoff doubles after threshold");
        check(UdpErrorPolicy.ReceiveBackoff(t + 8) == TimeSpan.FromMilliseconds(100) && UdpErrorPolicy.ReceiveBackoff(int.MaxValue) == TimeSpan.FromMilliseconds(100), "backoff is capped");
    }

    private static async Task ServeAsync(SnmpAgent agent, string label, Action<bool, string> check)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var endpoint = FreeEndpoint();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var run = agent.RunAsync(endpoint, stop.Token, () => ready.SetResult());
        await ready.Task.WaitAsync(timeout.Token);
        check(agent.ConnectionResetSuppressed == (OperatingSystem.IsWindows() && agent.SuppressConnectionReset), $"Windows ConnectionReset reporting disabled only where applicable{label}");

        // Mixed traffic: valid, wrong community and malformed packets keep received = sent + dropped.
        using (var client = new UdpClient())
        {
            await client.SendAsync(Get(NameOid), endpoint, timeout.Token);
            await client.SendAsync(Get(NameOid, "wrong"), endpoint, timeout.Token);
            await client.SendAsync(new byte[] { 0x30, 0xFF }, endpoint, timeout.Token);
            await client.SendAsync(Get(NameOid), endpoint, timeout.Token);
            for (var i = 0; i < 2; i++) await client.ReceiveAsync(timeout.Token);
            await Settle(agent, 4, timeout.Token);
            check(agent.Received == 4 && agent.Sent == 2 && agent.Dropped == 2, $"mixed traffic counters: received = sent + dropped{label}");
        }

        // A client that closes before its responses arrive makes Windows report ConnectionReset
        // (ICMP port unreachable) on the next receive. Linux does not, so this reproduces on Windows only.
        for (var round = 1; round <= 5; round++)
        {
            using (var abandoned = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            {
                var burst = Get(NameOid);
                for (var i = 0; i < 100; i++) await abandoned.SendAsync(burst, endpoint, timeout.Token);
            }
            using var follower = new UdpClient();
            await follower.SendAsync(Get(NameOid), endpoint, timeout.Token);
            UdpReceiveResult reply = default;
            var answered = false;
            try
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);
                wait.CancelAfter(TimeSpan.FromSeconds(3));
                reply = await follower.ReceiveAsync(wait.Token);
                answered = true;
            }
            catch (OperationCanceledException) when (!timeout.IsCancellationRequested) { }
            check(answered && reply.Buffer.Length > 0 && !run.IsCompleted,
                $"listener keeps serving after a client closes before its responses, round {round}{label}{(OperatingSystem.IsWindows() ? "" : " (ConnectionReset only reproduces on Windows)")}");
        }
        await Settle(agent, 4 + 5 * 101, timeout.Token);
        check(agent.Received == agent.Sent + agent.Dropped, $"abandoned-client counters balance: {agent.Received} = {agent.Sent} + {agent.Dropped}{label}");

        stop.Cancel();
        await run;
        check(run.IsCompletedSuccessfully, $"stop after abandoned clients is a normal cancellation{label}");
        var restart = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var stopAgain = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);
        var again = agent.RunAsync(endpoint, stopAgain.Token, () => restart.SetResult());
        await restart.Task.WaitAsync(timeout.Token);
        stopAgain.Cancel();
        await again;
        check(again.IsCompletedSuccessfully, $"same endpoint restarts after abandoned-client rounds{label}");
    }

    // Wait until every sent datagram has been accounted for (received and resolved) or time runs out.
    private static async Task Settle(SnmpAgent agent, long expected, CancellationToken token)
    {
        for (var i = 0; i < 300 && !(agent.Received >= expected && agent.Received == agent.Sent + agent.Dropped); i++)
            await Task.Delay(10, token);
    }

    private static IPEndPoint FreeEndpoint()
    {
        using var reservation = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        return (IPEndPoint)reservation.Client.LocalEndPoint!;
    }

    private static byte[] Get(string oid, string community = "public")
    {
        var w = new AsnWriter(AsnEncodingRules.BER);
        using (w.PushSequence())
        {
            w.WriteInteger(1); w.WriteOctetString(Encoding.UTF8.GetBytes(community));
            using (w.PushSequence(new Asn1Tag(TagClass.ContextSpecific, 0, true)))
            {
                w.WriteInteger(7); w.WriteInteger(0); w.WriteInteger(0);
                using (w.PushSequence())
                using (w.PushSequence()) { w.WriteObjectIdentifier(oid); w.WriteNull(); }
            }
        }
        return w.Encode();
    }
}
