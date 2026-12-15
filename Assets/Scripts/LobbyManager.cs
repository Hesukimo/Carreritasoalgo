using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using UnityEngine.InputSystem;

public class LobbyManager : MonoBehaviour
{
	private const string GameSceneName = "Escena";

	private bool startingGame = false;

	void Update()
	{
		if (Keyboard.current != null &&
			Keyboard.current.gKey.wasPressedThisFrame)
		{
			StartGame();
		}
	}

	public void StartGame()
	{
		if (startingGame)
			return;

		if (NetworkManager.Singleton == null)
		{
			Debug.LogError("No existe NetworkManager.");
			return;
		}

		if (!NetworkManager.Singleton.IsListening)
		{
			Debug.LogWarning("Primero debes iniciar el Host.");
			return;
		}

		if (!NetworkManager.Singleton.IsServer)
		{
			Debug.LogWarning("Solo el Host puede iniciar la partida.");
			return;
		}

		int jugadores = NetworkManager.Singleton.ConnectedClientsList.Count;

		if (jugadores < 2)
		{
			Debug.LogWarning(
				"Necesitas al menos 2 jugadores para comenzar. Actualmente: "
				+ jugadores
			);
			return;
		}

		startingGame = true;

		Debug.Log("Iniciando partida con " + jugadores + " jugadores.");

		// Nos suscribimos ANTES de cargar la escena (evitando duplicados)
		NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnGameSceneLoaded;
		NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnGameSceneLoaded;

		SceneEventProgressStatus status =
			NetworkManager.Singleton.SceneManager.LoadScene(
				GameSceneName,
				LoadSceneMode.Single
			);

		if (status != SceneEventProgressStatus.Started)
		{
			startingGame = false;
			NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnGameSceneLoaded;
			Debug.LogError("Error al cargar Escena: " + status);
		}
	}

	// Estático: sigue funcionando aunque este objeto se destruya al cambiar de escena
	private static void OnGameSceneLoaded(
		string sceneName,
		LoadSceneMode loadSceneMode,
		List<ulong> clientsCompleted,
		List<ulong> clientsTimedOut)
	{
		if (sceneName != GameSceneName)
			return;

		// Nos desuscribimos para que no se repita
		if (NetworkManager.Singleton != null)
			NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnGameSceneLoaded;

		if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer)
			return;

		// Buscar el HostTeleportButton que vive en la escena de juego
		HostTeleportButton teleporter = Object.FindFirstObjectByType<HostTeleportButton>();

		if (teleporter == null)
		{
			Debug.LogError("No se encontró HostTeleportButton en la escena " + sceneName);
			return;
		}

		teleporter.TeleportAllPlayers();

		// Estadisticas: empieza a contar la ronda
		if (StatsManager.Instance != null) StatsManager.Instance.BeginRound();
		Debug.Log("Jugadores teletransportados a sus posiciones.");
	}
}