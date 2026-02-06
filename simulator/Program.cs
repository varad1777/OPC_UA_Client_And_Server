using Opc.Ua;
using Opc.Ua.Configuration;
using Opc.Ua.Server;

internal class Program
{
    static async Task Main()
    {
        var application = new ApplicationInstance
        {
            ApplicationName = "OPC UA Simulator",
            ApplicationType = ApplicationType.Server
        };

        var config = new ApplicationConfiguration
        {
            ApplicationName = "OPC UA Simulator",
            ApplicationType = ApplicationType.Server,
            

            SecurityConfiguration = new SecurityConfiguration
            {
                ApplicationCertificate = new CertificateIdentifier
                {
                    StoreType = "Directory",
                    StorePath = "pki/own",
                    SubjectName = "CN=OPC UA Simulator"
                },
                TrustedPeerCertificates = new CertificateTrustList
                {
                    StoreType = "Directory",
                    StorePath = "pki/trusted"
                },
                RejectedCertificateStore = new CertificateTrustList
                {
                    StoreType = "Directory",
                    StorePath = "pki/rejected"
                },
                AutoAcceptUntrustedCertificates = true
            },

            ServerConfiguration = new ServerConfiguration
            {
                BaseAddresses =
                {
                    "opc.tcp://localhost:4840/Simulator"
                }
            },

            TransportQuotas = new TransportQuotas(),
            TraceConfiguration = new TraceConfiguration()
        };

        // 🔑 IMPORTANT: bind config FIRST
        await config.Validate(ApplicationType.Server);
        application.ApplicationConfiguration = config;

        // 🔑 CORRECT overload — NO XML loading
        bool certOk = await application.CheckApplicationInstanceCertificate(
            silent: true,
            minimumKeySize: 2048
        );

        if (!certOk)
        {
            throw new Exception("Application instance certificate invalid or missing");
        }

        await application.Start(new SimulatorServer());

        Console.WriteLine("✅ OPC UA Simulator running");
        Console.WriteLine("📡 Endpoint: opc.tcp://localhost:4840/Simulator");
        Console.WriteLine("📁 Certificates stored in ./pki");
        Console.WriteLine("Press ENTER to stop...");
        Console.ReadLine();
    }
}
