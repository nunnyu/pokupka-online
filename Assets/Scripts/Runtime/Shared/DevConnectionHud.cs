using Unity.Netcode;
using UnityEngine;

namespace Pokupka
{
    // Dev-only buttons to start a host, client or server.
    public class DevConnectionHud : MonoBehaviour
    {
        const float k_Width = 160f;
        const float k_Height = 120f;

        void OnGUI()
        {
            var networkManager = NetworkManager.Singleton;
            if (networkManager == null)
            {
                return;
            }

            // Kept away from the corners so it stays visible when the game view is zoomed in and crops the edges.
            float x = (Screen.width - k_Width) * 0.5f;
            if (!networkManager.IsClient && !networkManager.IsServer)
            {
                GUILayout.BeginArea(new Rect(x, (Screen.height - k_Height) * 0.5f, k_Width, k_Height));
                if (GUILayout.Button("Host"))
                {
                    networkManager.StartHost();
                }
                if (GUILayout.Button("Client"))
                {
                    networkManager.StartClient();
                }
                if (GUILayout.Button("Server"))
                {
                    networkManager.StartServer();
                }
            }
            else
            {
                GUILayout.BeginArea(new Rect(x, Screen.height * 0.15f, k_Width, k_Height));
                string role = networkManager.IsHost ? "Host" : networkManager.IsServer ? "Server" : "Client";
            }
            GUILayout.EndArea();
        }
    }
}
