using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
#if UNITY_6000_2_OR_NEWER
using UnityEngine.UnityConsent;
#endif

//Recoge las estadisticas de cada ronda (SOLO en el host/servidor):
public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance { get; private set; }

    //TEST CONSENT
    [SerializeField] private bool grantConsentForTesting = true;

    //Objetos que han salido en la ronda: (quien, cual)
    private readonly List<(ulong clientId, PowerUps type)> _granted = new();
    private readonly List<ulong> _participants = new();
    private readonly Dictionary<ulong, int> _itemHits = new();

    private bool _roundActive;
    private double _startTime;
    private int _playerCount;
    private int _itemsUsed;
    private int _tackles;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        Events.OnPowerUpGranted += HandleGranted;
        Events.OnPowerUpUsed += HandleUsed;
    }

    private void OnDisable()
    {
        Events.OnPowerUpGranted -= HandleGranted;
        Events.OnPowerUpUsed -= HandleUsed;
    }

    private IEnumerator Start()
    {
        //Relay shit
        yield return new WaitUntil(() => UnityServices.State == ServicesInitializationState.Initialized);
        if (grantConsentForTesting) GrantConsent();
    }

    //CONSENTIMIENTO JUEGO FINAL
    public void GrantConsent()
    {
#if UNITY_6000_2_OR_NEWER
        ConsentState state = EndUserConsent.GetConsentState();
        state.AnalyticsIntent = ConsentStatus.Granted;
        EndUserConsent.SetConsentState(state);
#else
        AnalyticsService.Instance.StartDataCollection();
#endif
    }

    //---------- Ronda ----------
    public void BeginRound()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || !nm.IsServer) return;

        _granted.Clear();
        _itemHits.Clear();
        _participants.Clear();
        foreach (ulong id in nm.ConnectedClientsIds) _participants.Add(id);

        _itemsUsed = 0;
        _tackles = 0;
        _playerCount = _participants.Count;
        _startTime = nm.ServerTime.Time;
        _roundActive = true;
    }

    public void EndRound(ulong winnerId)
    {
        var nm = NetworkManager.Singleton;
        if (!_roundActive || nm == null || !nm.IsServer) return;
        _roundActive = false; //Solo se envia una vez por ronda

        float duration = (float)(nm.ServerTime.Time - _startTime);
        Debug.Log($"[Stats] {duration:F1}s, usados={_itemsUsed}, placajes={_tackles}, salidos={_granted.Count}, ganador={winnerId}");

        _winnerCache = winnerId;
        ReportToPlayers(winnerId, duration);
        SendAnalytics(duration);
    }

    //Cada jugador guarda su resultado en su cuenta (Cloud Save)
    private void ReportToPlayers(ulong winnerId, float duration)
    {
        var nm = NetworkManager.Singleton;

        foreach (ulong id in _participants)
        {
            if (!nm.ConnectedClients.TryGetValue(id, out var client) || client.PlayerObject == null) continue;
            if (!client.PlayerObject.TryGetComponent(out PlayerStatsReporter reporter)) continue;

            _itemHits.TryGetValue(id, out int hits);
            reporter.ReportRoundRpc(id == winnerId, duration, hits);
        }
    }

    //Datos globales para las graficas (Analytics)
    private void SendAnalytics(float duration)
    {
        if (UnityServices.State != ServicesInitializationState.Initialized) return;

        string roundId = Guid.NewGuid().ToString("N");

        try
        {
            AnalyticsService.Instance.RecordEvent(new CustomEvent("roundSummary")
            {
                { "roundId", roundId },
                { "durationSeconds", duration },
                { "playerCount", _playerCount },
                { "itemsUsed", _itemsUsed },
                { "itemsGranted", _granted.Count },
                { "tackles", _tackles }
            });

            //Un evento por objeto: asi se puede agrupar por tipo en las graficas
            foreach (var item in _granted)
            {
                AnalyticsService.Instance.RecordEvent(new CustomEvent("powerUpResult")
                {
                    { "roundId", roundId },
                    { "powerUpType", item.type.ToString() },
                    { "isWinner", item.clientId == _winnerCache }
                });
            }

            AnalyticsService.Instance.Flush();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Stats] No se pudieron enviar: {e.Message}");
        }
    }

    //---------- Contadores ----------
    private ulong _winnerCache;

    private void HandleGranted(ulong clientId, PowerUps type)
    {
        if (_roundActive) _granted.Add((clientId, type));
    }

    private void HandleUsed(ulong clientId, PowerUps type)
    {
        if (_roundActive) _itemsUsed++;
    }

    //Llamar desde PenguinPush cuando un empujon acierta
    public void AddTackle()
    {
        if (_roundActive) _tackles++;
    }

    //Llamar desde BurritoHitbox cuando un jugador es golpeado por un objeto
    public void AddItemHit(ulong victimClientId)
    {
        if (!_roundActive) return;
        _itemHits.TryGetValue(victimClientId, out int n);
        _itemHits[victimClientId] = n + 1;
    }
}
