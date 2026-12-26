using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Pokupka
{
    // Starts the server on its own in dedicated server builds. Everywhere else DevConnectionHud starts the connection.
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public class CustomNetworkManager : MonoBehaviour
    {
        const string k_ListenAddress = "0.0.0.0";
        const int k_ServerFrameRate = 60;

        NetworkManager m_NetworkManager;

        static bool IsDedicatedServer => Application.platform
            is RuntimePlatform.LinuxServer or RuntimePlatform.WindowsServer or RuntimePlatform.OSXServer;

        void Start()
        {
            m_NetworkManager = GetComponent<NetworkManager>();
            m_NetworkManager.OnClientConnectedCallback += id => Debug.Log($"Client {id} connected");
            m_NetworkManager.OnClientDisconnectCallback += id => Debug.Log($"Client {id} disconnected");
            if (IsDedicatedServer)
            {
                StartDedicatedServer();
            }
        }

        void StartDedicatedServer()
        {
            Application.targetFrameRate = k_ServerFrameRate;
            var transport = GetComponent<UnityTransport>();
            ushort port = GetPort(transport.ConnectionData.Port);
            transport.SetConnectionData(k_ListenAddress, port, k_ListenAddress);
            if (m_NetworkManager.StartServer())
            {
                Debug.Log($"Server started on port {port}");
            }
            else
            {
                Debug.LogError($"Server failed to start on port {port}");
            }
        }

        // The port can be changed with "-port 1234" on the command line.
        static ushort GetPort(ushort defaultPort)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-port");
            bool hasPort = index >= 0 && index + 1 < args.Length;
            return hasPort && ushort.TryParse(args[index + 1], out ushort port) ? port : defaultPort;
        }
    }
}
