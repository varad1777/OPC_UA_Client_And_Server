using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;
using OpcUa.Application.Interfaces;
using OpcUa.Application.DTOs;

namespace OpcUa.Infrastructure.OPC
{
    public class OpcClient : IOpcClient, IDisposable
    {
        // making session inside the memory of this class
        private Session? _session;

        private readonly string _pkiPath = Path.Combine(Directory.GetCurrentDirectory(), "pki");

        public bool IsConnected => _session != null && _session.Connected;

        // the below function is basically used to create the secure connection with the opc ua server
        public async Task ConnectAsync(string serverUrl, CancellationToken ct = default)
            {
                try
                {

                    // creating the application instance like who i am 
                    var appInstance = new ApplicationInstance{
                        ApplicationName = "OpcUaWebApiClient",
                        ApplicationType = ApplicationType.Client
                            };


                            
                    // Ensure PKI directory structure exists
                    EnsureDirectory(_pkiPath);
                    EnsureDirectory(Path.Combine(_pkiPath, "own"));
                    EnsureDirectory(Path.Combine(_pkiPath, "trusted"));
                    EnsureDirectory(Path.Combine(_pkiPath, "rejected"));

                    // now lets build the application configuration, which basically tells about the client details
                    var config = new ApplicationConfiguration
                    {
                        ApplicationName = "OpcUaWebApiClient",
                        ApplicationUri = Utils.Format("urn:{0}:OpcUaWebApiClient", System.Net.Dns.GetHostName()), 
                        // urn -> uniform resource name , which is globalli unique identifier
                        ApplicationType = ApplicationType.Client,
                        ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = 60000 }, 
                        // if no keep live server will closed session 
                        SecurityConfiguration = new SecurityConfiguration
                        {
                            ApplicationCertificate = new CertificateIdentifier
                            {
                                StoreType = "Directory",
                                StorePath = Path.Combine(_pkiPath, "own"),
                                SubjectName = "CN=OpcUaWebApiClient"
                            },
                            TrustedPeerCertificates = new CertificateTrustList
                            {
                                StoreType = "Directory",
                                StorePath = Path.Combine(_pkiPath, "trusted")
                            },
                            RejectedCertificateStore = new CertificateTrustList
                            {
                                StoreType = "Directory",
                                StorePath = Path.Combine(_pkiPath, "rejected")
                            },
                            // For development/testing, we can auto-accept untrusted certificates.
                            AutoAcceptUntrustedCertificates = true, 
                            // in production, set this to false
                            AddAppCertToTrustedStore = true
                        },
                        // setting transport quatas and configurations, by default its opc ua tcp
                        TransportConfigurations = new TransportConfigurationCollection(),
                        // setting the transport quatas i.e max message size , max buffer size etc
                        TransportQuotas = new TransportQuotas()
                    };



                    ///////////////////////////////////////
                    // first client send the connection request to server
                    // client send certificate
                    // then server check the 4 things 
                    // 1 -> certificate integrity (certificate valid and cert expired)
                    // 2-> then application uri check
                    // 3 -> then truct -> is client certificate trusted by server
                    // 4 -> then security policy i.e same cryplto algo and same key size
                    /// /////////////////////////////////////

                    // now we need to assign this config to application instance
                    appInstance.ApplicationConfiguration = config;

                    // it just checks that the configuration is fine or not
                    await config.Validate(ApplicationType.Client);

                    // check the certificate is present or not , if not then create a new one
                    bool haveCert = await appInstance.CheckApplicationInstanceCertificate(silent: true, minimumKeySize:2048);
                    // silent true means -> do whatever automatically, because its .net web api application, we dont want to show any ui or prompt to user, if certificate is not present then just create it automatically

                    // bacically it create the certificate automantically if not present

                    // and minumum key size is 2048 bits means its secure enough
                    // i.e “Only accept or create certificates whose RSA key length is at least 2048 bits.”


                    if (!haveCert)
                    {
                        throw new Exception("Failed to create/load OPC UA client certificate.");
                    }


                    // basicallyt client certificate contain the public key , Application URI, and other information 
                    // clinet send certificate 
                    // sever send a random challenge , a number or byte array, 
                    // sign a challenge with private key
                    // and then send this to server
                    // server verify the signature with public key from certificate


                 
                 // loading the trust rules in the certificate validator
                 // this line required because, in OPC UA the server also send the certificate to client for mutual authentication
                 // and this line update the validator with trust rules so that client can verify the server certificate
                 //// this line basically, used to load the trusted certificates from the trusted store and add them to the certificate validator, so that when server send its certificate, client can check that certificate against the trusted certificates and decide whether to trust the server or not
                    await config.CertificateValidator.Update(config);

                    // choose which server endpoint to use, and true means secure endpoint and 15000 is timeout in ms

                    //// this line basically used to select the endpoint from the server, because server can have multiple endpoints with different security policies and different transport protocols, so client need to select which endpoint to use for connection, and in this line we are selecting the secure endpoint with a timeout of 15 seconds 
                    /// 
                    /// // basically it gives policies , model like (basic256sha256 , and model sign and encrypt) and also transport protocol like opc ua tcp or https etc, so client can select the endpoint based on its requirement, in our case we want to select secure endpoint with opc ua tcp protocol
                    var selectedEndpoint =  CoreClientUtils.SelectEndpoint(serverUrl, true, 15000);
                    // true means -> select only secure endpoints, if false then it will select both secure and non secure endpoints, but we want to select only secure endpoints because we want to have secure communication between client and server
                    // 15000 means -> if server does not respond within 15 seconds then throw timeout
                    
                    // now getting config and creating the configured endpoint
                    var endpointConfiguration = EndpointConfiguration.Create(config);

                    // creating the configured endpoint
                    var configuredEndpoint = new ConfiguredEndpoint(null, selectedEndpoint, endpointConfiguration);

                    // gettig client certoficate

                    // var userCert = config.SecurityConfiguration.ApplicationCertificate.Certificate;
                    // var identity = new UserIdentity(userCert);

                    
                    // this means open a connection 
                    // it will return the session object
                    //_session is now your live connection to the server — you can read/write/subscribe after this.
                    _session = await Session.Create(
                        config, // our application configuration
                        configuredEndpoint, // the configured endpoint we want to connect to
                        false, // do not update the endppoint, if true client will ask the server to update endpoint 
                        "OpcUaWebApiClientSession", // just the session name
                        60000, // session timeout in ms
                        // new UserIdentity("varad1777","Varad@123"), // username and password, currently we are using anonymous user, but if your server require username and password then you can use this line and comment the below line
                        new UserIdentity(), // currently anonymous user
                        null
                    );

                    Console.WriteLine($"✅ Connected to: {serverUrl}");
                }
                catch (Exception ex)
                {
                    // Detailed error logging
                    throw new Exception($"❌ Connection error: {ex.Message}", ex);
                }
            }

     
     
     
       
       
       
        public async Task<object?> ReadNodeAsync(string nodeId, CancellationToken ct = default)
                {
                    if (_session == null)
                        throw new InvalidOperationException("OPC UA session is not connected.");

                    var parsedNodeId = NodeId.Parse(nodeId);

                    var result = await _session.ReadValueAsync(parsedNodeId, ct);

                    if (StatusCode.IsBad(result.StatusCode))
                        throw new Exception($"Read failed: {result.StatusCode}");

                    return result.Value;
                 }


                 

            public async Task<bool> WriteNodeAsync(
            string nodeId,
            object value,
            CancellationToken ct = default)
                {
                    if (_session == null || !_session.Connected)
                        throw new InvalidOperationException("OPC UA session is not connected.");

                    if (value == null)
                        throw new ArgumentNullException(nameof(value));

                    var valueToWrite = new WriteValue
                    {
                        NodeId = NodeId.Parse(nodeId),
                        AttributeId = Attributes.Value,
                        Value = new DataValue(new Variant(value))
                    };

                    var response = await _session.WriteAsync(
                        null,
                        new WriteValueCollection { valueToWrite },
                        ct
                    );

                    if (response?.Results == null || response.Results.Count == 0)
                        return false;

                    return StatusCode.IsGood(response.Results[0]);
                }



        public async Task SubscribeToNodeAsync(
            string nodeId,
            Func<string, object, Task> onValueChanged,
            CancellationToken ct = default)
        {

            
            if (_session == null || !_session.Connected)
                throw new InvalidOperationException("OPC UA session is not connected.");

            // this basicaklly create a new opc subcription model 
            var subscription = new Subscription(_session.DefaultSubscription)
            {
                PublishingInterval = 1000
            };
            // server push the value at every 1 second


            // now below code create the MoniteredItem, which is Node in server that you want to track,


            var item = new MonitoredItem(subscription.DefaultItem)
            {
                DisplayName = nodeId, // just name
                StartNodeId = NodeId.Parse(nodeId), // tell the monitor which Node you want to monitor
                SamplingInterval = 500 // it just how often server checks the value internally , if value changed then it decide that the current value and the last updated is different so the values push to client    
            };

            item.Notification += async (monitoredItem, e) =>
            {
                foreach (var value in monitoredItem.DequeueValues())
                {
                    await onValueChanged(nodeId, value.Value);
                }
            };

            subscription.AddItem(item);
            _session.AddSubscription(subscription);
            await subscription.CreateAsync(ct);
        }


        public async Task DisconnectAsync()
        {
            if (_session != null)
            {
                await _session.CloseAsync();
                _session.Dispose();
                _session = null;
            }
        }



        public void BrowseRecursive(NodeId nodeId, int indent)
        {
            ReferenceDescriptionCollection refs;
            byte[] continuationPoint;

            _session.Browse(
                null,
                null,
                nodeId,
                0,
                BrowseDirection.Forward,
                ReferenceTypeIds.HierarchicalReferences,
                true,
                (uint)(NodeClass.Object | NodeClass.Variable),
                out continuationPoint,
                out refs
            );

            foreach (var rd in refs)
            {
                if (rd.NodeClass == NodeClass.Variable &&
                        rd.NodeId.NamespaceIndex == 2)
                    {
                        var value = _session.ReadValue((NodeId)rd.NodeId);

                        Console.WriteLine(
                            $"📟 {rd.BrowseName.Name} | {rd.NodeId} = {value.Value}"
                        );
                    }

                // 🔁 Recurse
                if (rd.NodeClass == NodeClass.Object)
                {
                    BrowseRecursive((NodeId)rd.NodeId, indent + 1);
                }
            }
        }



       public void BrowseAndPrint()
        {
            if (_session == null)
            {
                Console.WriteLine("❌ Session is null");
                return;
            }

            Console.WriteLine("🔍 Browsing ObjectsFolder...\n");

            BrowseRecursive(ObjectIds.ObjectsFolder, 0);
        }



        
        
        private void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }

        public void Dispose()
        {
            _session?.Dispose();
        }
    }
}