using Unity.Netcode;
using UnityEngine;

public class NetDebug : MonoBehaviour
{
    private void Start()
    {
        var nm = NetworkManager.Singleton;
        nm.OnClientDisconnectCallback += id =>
            Debug.LogWarning($"[Net] Cliente {id} desconectado. Motivo: '{nm.DisconnectReason}'");
        nm.OnTransportFailure += () => Debug.LogError("[Net] Fallo del transporte");
    }
}
