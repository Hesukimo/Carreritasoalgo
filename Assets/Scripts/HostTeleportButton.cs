using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class HostTeleportButton : NetworkBehaviour
{
    public Transform[] playerPositions;
    public CountdownUI countdownUI;

    private double _horaSalida;

    public void TeleportAllPlayers()
    {
        // Only the Host/Server can initiate this
        if (!IsServer) return;

        // No reiniciar si ya hay una cuenta atrás en marcha
        if (NetworkManager.ServerTime.Time < _horaSalida) return;

        foreach (NetworkClient client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject != null &&
                client.PlayerObject.TryGetComponent(out PlayerTeleportHandler teleportHandler))
            {
                // Get the player's OwnerClientId
                ulong ownerId = client.ClientId;

                // Check that the ID is within the array bounds
                if ((int)ownerId >= playerPositions.Length) continue;

                // Get the position corresponding to the OwnerID
                Transform target = playerPositions[ownerId];

                teleportHandler.TeleportOwnerRpc(
                    target.position,
                    target.rotation
                );
            }
        }

        // Momento en el que sale el "¡YA!": 0.5 s de margen + 3 s de cuenta
        _horaSalida = NetworkManager.ServerTime.Time + 3.5;
        StartCountdownRpc(_horaSalida);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void StartCountdownRpc(double horaSalida)
    {
        countdownUI.Play(horaSalida);
    }
}