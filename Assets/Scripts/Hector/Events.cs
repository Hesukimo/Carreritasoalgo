using System;
using UnityEngine;
public static class Events
{
    //SERVIDOR
    /// Un jugador ha tocado una caja de objetos.
    public static event Action<ulong> OnItemBoxCollected;

    /// El servidor ha rolleado un objeto para ese cliente.
    public static event Action<ulong, PowerUps> OnPowerUpRolled;

    /// El servidor ha dado efectivamente el objeto al jugador.
    public static event Action<ulong, PowerUps> OnPowerUpGranted;

    /// Un jugador ha usado su objeto (aquí poner efectos reales).
    public static event Action<ulong, PowerUps> OnPowerUpUsed;

    /// Un jugador ha usado un burrito.
	public static event Action<ulong, Vector3, float, float, float> OnBurritoKnockback;

    /// Ha cambiado el objeto de CUALQUIER jugador (clientId, tipo). Para el icono encima del pinguinoi>
    public static event Action<ulong, PowerUps> OnPlayerPowerUpChanged;

    /// Ha cambiado la posición en carrera de un jugador (clientId, posición, total de jugadores).
    public static event Action<ulong, int, int> OnRacePositionChanged;

    // CLIENTE
    /// El jugador local pulsó el botón de usar objeto.
    public static event Action OnUseInputPressed;

    /// El jugador local cambia de posición en la carrera
    public static event Action<int> OnPositionChange;

    /// Cambió el objeto que tiene el jugador LOCAL (para la HUD).
    public static event Action<PowerUps> OnLocalPowerUpChanged;

    public static void PositionChange(int newPosition) => OnPositionChange?.Invoke(newPosition);
    public static void RaiseRacePositionChanged(ulong clientId, int position, int total) => OnRacePositionChanged?.Invoke(clientId, position, total);
    public static void RaiseItemBoxCollected(ulong clientId) => OnItemBoxCollected?.Invoke(clientId);
    public static void RaisePowerUpRolled(ulong clientId, PowerUps type) => OnPowerUpRolled?.Invoke(clientId, type);
    public static void RaisePowerUpGranted(ulong clientId, PowerUps type) => OnPowerUpGranted?.Invoke(clientId, type);
    public static void RaisePowerUpUsed(ulong clientId, PowerUps type) => OnPowerUpUsed?.Invoke(clientId, type);
    public static void RaiseUseInputPressed() => OnUseInputPressed?.Invoke();
    public static void RaiseLocalPowerUpChanged(PowerUps type) => OnLocalPowerUpChanged?.Invoke(type);
    public static void RaisePlayerKnockback(ulong clientId, Vector3 direction, float horizontalForce, float verticalForce, float duration) => OnBurritoKnockback?.Invoke(clientId, direction, horizontalForce, verticalForce, duration);
    public static void RaisePlayerPowerUpChanged(ulong clientId, PowerUps type) => OnPlayerPowerUpChanged?.Invoke(clientId, type);

    public static event Action<ulong> OnTackle;
    public static void RaiseTackle(ulong clientId) => OnTackle?.Invoke(clientId);

    public static event Action<ulong, float, float> OnSpeedBoost;
    public static void RaiseSpeedBoost(ulong clientId, float multiplier, float duration)
        => OnSpeedBoost?.Invoke(clientId, multiplier, duration);
    // Evita suscriptores "fantasma" si desactivas Reload Domain al entrar en Play Mode.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEvents()
    {
        OnPositionChange = null;
        OnRacePositionChanged = null;
        OnItemBoxCollected = null;
        OnPowerUpRolled = null;
        OnPowerUpGranted = null;
        OnPowerUpUsed = null;
        OnUseInputPressed = null;
        OnLocalPowerUpChanged = null;
        OnPlayerPowerUpChanged = null;
        OnBurritoKnockback = null;
        OnSpeedBoost = null;
        OnTackle = null;
    }
}