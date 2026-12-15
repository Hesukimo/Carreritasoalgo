using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.Core;
using UnityEngine;

public enum PlayerStat { Wins, Losses, Matches, WinRate, HitByItems, TimePlayedMinutes }

public class PlayerStatsService : MonoBehaviour
{
    public static PlayerStatsService Instance { get; private set; }

    private const string KWins = "wins";
    private const string KLosses = "losses";
    private const string KMatches = "matches";
    private const string KHits = "hitByItems";
    private const string KTime = "timePlayed";

    public int Wins { get; private set; }
    public int Losses { get; private set; }
    public int Matches { get; private set; }
    public int HitByItems { get; private set; }
    public float TimePlayedSeconds { get; private set; }

    //Porcentaje de 0 a 100
    public float WinRate => Matches > 0 ? 100f * Wins / Matches : 0f;

    public bool Loaded { get; private set; }

    //Para refrescar la UI
    public event Action OnStatsChanged;

    private Task _loadTask;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        _loadTask = LoadAsync();
    }

    //Valor de una estadistica
    public float Get(PlayerStat stat)
    {
        switch (stat)
        {
            case PlayerStat.Wins: return Wins;
            case PlayerStat.Losses: return Losses;
            case PlayerStat.Matches: return Matches;
            case PlayerStat.WinRate: return WinRate;
            case PlayerStat.HitByItems: return HitByItems;
            case PlayerStat.TimePlayedMinutes: return TimePlayedSeconds / 60f;
            default: return 0f;
        }
    }

    //public bool IsUnlocked(SkinDefinition skin) => skin != null && skin.IsUnlocked(this);

    //---------- Cloud Save ----------

    //Los servicios y el login los hace el RelayManager
    private async Task WaitForServices()
    {
        float timeout = 60f;
        while (timeout > 0f &&
               (UnityServices.State != ServicesInitializationState.Initialized ||
                !AuthenticationService.Instance.IsSignedIn))
        {
            await Task.Delay(250);
            timeout -= 0.25f;
        }

        if (UnityServices.State != ServicesInitializationState.Initialized ||
            !AuthenticationService.Instance.IsSignedIn)
            throw new TimeoutException("Servicios no disponibles");
    }

    private async Task LoadAsync()
    {
        try
        {
            await WaitForServices();

            var data = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { KWins, KLosses, KMatches, KHits, KTime });

            Wins = ReadInt(data, KWins);
            Losses = ReadInt(data, KLosses);
            Matches = ReadInt(data, KMatches);
            HitByItems = ReadInt(data, KHits);
            TimePlayedSeconds = data.TryGetValue(KTime, out var t) ? t.Value.GetAs<float>() : 0f;

            Loaded = true;
            OnStatsChanged?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[PlayerStats] No se pudieron cargar: {e.Message}");
        }
    }

    private static int ReadInt(Dictionary<string, Item> data, string key)
        => data.TryGetValue(key, out var item) ? item.Value.GetAs<int>() : 0;

    private async Task SaveAsync()
    {
        try
        {
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object>
            {
                { KWins, Wins },
                { KLosses, Losses },
                { KMatches, Matches },
                { KHits, HitByItems },
                { KTime, TimePlayedSeconds }
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[PlayerStats] No se pudieron guardar: {e.Message}");
        }
    }

    //---------- Rondas ----------

    //Lo llama PlayerStatsReporter en el cliente dueno, al terminar cada ronda
    public async void RecordRound(bool won, float durationSeconds, int itemHits)
    {
        try { if (_loadTask != null) await _loadTask; } catch { }

        //Validacion
        if (!Loaded)
        {
            Debug.LogWarning("[PlayerStats] Estadisticas sin cargar, ronda no guardada.");
            return;
        }

        Matches++;
        if (won) Wins++; else Losses++;
        HitByItems += Mathf.Max(0, itemHits);
        TimePlayedSeconds += Mathf.Max(0f, durationSeconds);

        OnStatsChanged?.Invoke();
        Debug.Log($"[PlayerStats] {(won ? "Victoria" : "Derrota")} | partidas={Matches} wins={Wins} winrate={WinRate:F0}% golpes={HitByItems} tiempo={TimePlayedSeconds / 60f:F1}min");

        await SaveAsync();
    }
}
