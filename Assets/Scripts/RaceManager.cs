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

    [Tooltip("Texto donde cada jugador ve su posición (opcional)")]
    [SerializeField] private TMP_Text textoPosicion;

    [SerializeField] private float intervalo = 0.1f;

    [Tooltip("Ventaja en Z necesaria para adelantar (evita que la posición parpadee)")]
    [SerializeField] private float margenAdelantamiento = 0.2f;

    // Solo se usan en el servidor
    private readonly List<NetworkClient> _orden = new List<NetworkClient>();
    private readonly Dictionary<ulong, (int posicion, int total)> _ultimas = new Dictionary<ulong, (int, int)>();
    private float _temporizador;

    public override void OnNetworkSpawn()
    {
        _orden.Clear();
        _ultimas.Clear();
    }

    private void Update()
    {
        if (!IsSpawned || !IsServer) return;

        _temporizador -= Time.deltaTime;
        if (_temporizador > 0f) return;
        _temporizador = intervalo;

        ActualizarJugadores();
        Ordenar();
        NotificarCambios();
    }

    private void ActualizarJugadores()
    {
        // Quitar a los que se han ido
        for (int i = _orden.Count - 1; i >= 0; i--)
        {
            NetworkClient c = _orden[i];
            if (c.PlayerObject == null || !NetworkManager.ConnectedClients.ContainsKey(c.ClientId))
            {
                _ultimas.Remove(c.ClientId);
                _orden.RemoveAt(i);
            }
        }

        // Añadir a los nuevos
        foreach (NetworkClient c in NetworkManager.ConnectedClientsList)
        {
            if (c.PlayerObject != null && !_orden.Contains(c)) _orden.Add(c);
        }
    }

    // Se parte del orden anterior: solo adelanta quien supera el margen en Z
    private void Ordenar()
    {
        for (int i = 1; i < _orden.Count; i++)
        {
            for (int j = i; j > 0 && Z(_orden[j]) > Z(_orden[j - 1]) + margenAdelantamiento; j--)
            {
                (_orden[j], _orden[j - 1]) = (_orden[j - 1], _orden[j]);
            }
        }
    }

    private static float Z(NetworkClient c) => c.PlayerObject.transform.position.z;

    private void NotificarCambios()
    {
        int total = _orden.Count;

        for (int i = 0; i < total; i++)
        {
            ulong id = _orden[i].ClientId;
            var actual = (posicion: i + 1, total);

            if (_ultimas.TryGetValue(id, out var anterior) && anterior == actual) continue;
            _ultimas[id] = actual;

            // Evento en el servidor
            Events.RaiseRacePositionChanged(id, actual.posicion, total);

            // Aviso solo al jugador afectado
            PosicionCambiadaRpc(actual.posicion, total, RpcTarget.Single(id, RpcTargetUse.Temp));
        }
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void PosicionCambiadaRpc(int posicion, int total, RpcParams rpcParams = default)
    {
        if (textoPosicion != null) textoPosicion.text = $"{posicion}º / {total}";
        Events.PositionChange(posicion);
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