using System;
using System.Collections;
using TMPro;
using UnityEngine;

public class PlayerStatsUI : MonoBehaviour
{
    [Tooltip("Panel hijo que se muestra cuando las estadísticas están cargadas")]
    [SerializeField] private GameObject panel;

    [Header("Textos")]
    [SerializeField] private TMP_Text victorias;
    [SerializeField] private TMP_Text derrotas;
    [SerializeField] private TMP_Text partidas;
    [SerializeField] private TMP_Text porcentajeVictorias;
    [SerializeField] private TMP_Text golpesRecibidos;
    [SerializeField] private TMP_Text tiempoJugado;

    private PlayerStatsService _stats;

    private void OnEnable()
    {
        if (panel != null) panel.SetActive(false);
        StartCoroutine(Conectar());
    }

    private void OnDisable()
    {
        if (_stats != null) _stats.OnStatsChanged -= Refrescar;
        _stats = null;
    }

    private IEnumerator Conectar()
    {
        // Esperar al servicio
        while (PlayerStatsService.Instance == null) yield return null;

        _stats = PlayerStatsService.Instance;
        _stats.OnStatsChanged += Refrescar;

        // Si ya se cargaron antes de abrir este canvas
        if (_stats.Loaded) Refrescar();
    }

    private void Refrescar()
    {
        if (panel != null) panel.SetActive(true);

        Escribir(victorias, "Wins: " + _stats.Wins.ToString());
        Escribir(derrotas, "Losses: " + _stats.Losses.ToString());
        Escribir(partidas, "Games Played: " + _stats.Matches.ToString());
        Escribir(porcentajeVictorias, "Win Rate: " + $"{_stats.WinRate:F0}%");
        Escribir(golpesRecibidos, "Hits Received: " + _stats.HitByItems.ToString());

        TimeSpan t = TimeSpan.FromSeconds(_stats.TimePlayedSeconds);
        Escribir(tiempoJugado, "Playtime: " + $"{(int)t.TotalHours}h {t.Minutes}m");
    }

    private static void Escribir(TMP_Text texto, string valor)
    {
        if (texto != null) texto.text = valor;
    }
}