using System.Net;
using System.Net.Sockets;
using System.Text;

public static class GatewayDiscoveryService
{
    public static void Start(int tcpPort)
    {
        Task.Run(() =>
        {
            using var udp = new UdpClient(8888);
            var ep = new IPEndPoint(IPAddress.Any, 0);

            Console.WriteLine("🔎 UDP Discovery Service running on port 8888");

            while (true)
            {
                var data = udp.Receive(ref ep);
                var msg = Encoding.UTF8.GetString(data);

                if (msg == "WHO_IS_GATEWAY?")
                {
                    string ip = GetLocalIPAddress();
                    string reply = $"I_AM_GATEWAY:{ip}:{tcpPort}";

                    byte[] resp = Encoding.UTF8.GetBytes(reply);
                    udp.Send(resp, resp.Length, ep);

                    Console.WriteLine($"📣 Discovery reply sent to {ep.Address}");
                }
            }
        });
    }

    private static string GetLocalIPAddress()
    {
        foreach (var ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
                return ip.ToString();
        }

        return "127.0.0.1";
    }
}
