using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class RaceManager : NetworkBehaviour
{
    public static RaceManager Instance { get; private set; }

    // Variable que determina si la carrera ha terminado
    public static bool GameOver => Instance != null && Instance.GameOverState.Value;

    // Clientes que ya han llegado a la meta.
    public NetworkList<ulong> ArrivedPenguins = new NetworkList<ulong>();

    // Estado sincronizado de la carrera.
    public NetworkVariable<bool> GameOverState = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    // ID del último pingüino
    public NetworkVariable<ulong> WinnerID = new NetworkVariable<ulong>(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    [Tooltip("Texto donde se muestra tu posición (opcional)")]
    [SerializeField] private TMP_Text textoPosicion;

    // Jugadores ordenados: el índice 0 va primero
    private readonly List<NetworkObject> _clasificacion = new List<NetworkObject>();
    public IReadOnlyList<NetworkObject> Clasificacion => _clasificacion;

    private void Update()
    {
        NetworkManager manager = NetworkManager.Singleton;
        if (manager == null || !manager.IsListening)
        {
            _clasificacion.Clear();
            if (textoPosicion != null) textoPosicion.text = "";
            return;
        }

        _clasificacion.Clear();
        foreach (NetworkObject obj in manager.SpawnManager.SpawnedObjectsList)
        {
            if (obj.IsPlayerObject) _clasificacion.Add(obj);
        }

        _clasificacion.Sort(Comparar);

        if (textoPosicion != null)
        {
            int posicion = GetPosicion(manager.LocalClientId);
            textoPosicion.text = posicion > 0 ? $"{posicion}º / {_clasificacion.Count}" : "";
        }
    }

    // Mayor Z = más adelantado. En caso de empate, por ID para que no parpadee
    private static int Comparar(NetworkObject a, NetworkObject b)
    {
        int porZ = b.transform.position.z.CompareTo(a.transform.position.z);
        return porZ != 0 ? porZ : a.OwnerClientId.CompareTo(b.OwnerClientId);
    }

    // Devuelve 1, 2, 3... o 0 si ese jugador no está
    public int GetPosicion(ulong clientId)
    {
        for (int i = 0; i < _clasificacion.Count; i++)
        {
            if (_clasificacion[i].OwnerClientId == clientId) return i + 1;
        }
        return 0;
    }

    public override void OnNetworkSpawn()
    {
        Instance = this;
    }

    public override void OnNetworkDespawn()
    {
        if (Instance == this) { Instance = null; }
    }

    public void RegistrarLlegada(NetworkObject player)
    {
        // Calcular llegadas en el servidor solo!
        if (!IsServer || GameOver || player == null) { return; }

        ulong clientId = player.OwnerClientId;

        // No contar al mismo pingüino
        if (ArrivedPenguins.Contains(clientId)) { return; }
        ArrivedPenguins.Add(clientId);
        int jugadoresTotales = NetworkManager.Singleton.ConnectedClientsIds.Count;

        Debug.Log($"Penguin {clientId} got to the goal " + $"{ArrivedPenguins.Count} out of {jugadoresTotales}");

        // Estadisticas: la ronda se decide cuando solo queda uno sin llegar
        if (jugadoresTotales > 1 && ArrivedPenguins.Count == jugadoresTotales - 1 && StatsManager.Instance != null)
        {
            foreach (ulong id in NetworkManager.Singleton.ConnectedClientsIds)
            {
                if (!ArrivedPenguins.Contains(id)) { StatsManager.Instance.EndRound(id); break; }
            }
        }

        // Establecer ID del ganador en caso de que los demás hayan llegado
        if (ArrivedPenguins.Count >= jugadoresTotales)
        {
            WinnerID.Value = clientId;
            GameOverState.Value = true;

            Debug.Log($"Congrats {clientId} on not dying!");
        }
    }

    public bool HasArrived(ulong clientId)
    {
        return ArrivedPenguins.Contains(clientId);
    }
}