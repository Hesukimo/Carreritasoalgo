using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class CountdownUI : MonoBehaviour
{
    [SerializeField] private Image imagen;
    [Tooltip("En este orden: 3, 2, 1, ¡YA!")]
    [SerializeField] private Sprite[] sprites = new Sprite[4];

    [Header("Sonido (opcional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip pitido;
    [SerializeField] private AudioClip pitidoSalida;

    [SerializeField] private float duracionYa = 1.2f;

    private Coroutine rutina;

    void Awake()
    {
        imagen.enabled = false;
        imagen.preserveAspect = true;
        imagen.raycastTarget = false;
    }

    public void Play(double horaSalida)
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = StartCoroutine(Cuenta(horaSalida));
    }

    private IEnumerator Cuenta(double horaSalida)
    {
        int pasoActual = -1;
        imagen.enabled = false;

        while (true)
        {
            // Segundos desde que debe aparecer el "3"
            float t = (float)(NetworkManager.Singleton.ServerTime.Time - (horaSalida - 3.0));

            if (t >= 3f + duracionYa) break;

            if (t >= 0f)
            {
                int paso = Mathf.Min((int)t, 3); // 0="3", 1="2", 2="1", 3="¡YA!"

                if (paso != pasoActual)
                {
                    pasoActual = paso;
                    imagen.sprite = sprites[paso];
                    imagen.enabled = true;

                    AudioClip clip = paso == 3 ? pitidoSalida : pitido;
                    if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);

                    if (paso == 3) LiberarJugador();
                }

                if (paso < 3) AnimarNumero(t - paso);
                else AnimarYa((t - 3f) / duracionYa);
            }

            yield return null;
        }

        LiberarJugador(); // por si un tirón de frames se saltó el "¡YA!"
        imagen.enabled = false;
        rutina = null;
    }

    // t va de 0 a 1: entra enorme, rebota, se queda y sale creciendo
    private void AnimarNumero(float t)
    {
        float escala, alpha = 1f, giro = 0f;

        if (t < 0.3f)
        {
            float p = t / 0.3f;
            escala = Mathf.LerpUnclamped(3.5f, 1f, EaseOutBack(p));
            giro = Mathf.Lerp(-20f, 0f, p);
            alpha = Mathf.Clamp01(p * 2f);
        }
        else if (t < 0.75f)
        {
            escala = 1f + (t - 0.3f) * 0.15f; // ligero "respirar"
        }
        else
        {
            float p = (t - 0.75f) / 0.25f;
            escala = Mathf.Lerp(1.07f, 0f, p * p); // se encoge antes del siguiente
            alpha = 1f - p * p;
        }

        Aplicar(escala, alpha, giro);
    }

    // El "¡YA!" explota desde pequeño y sale disparado hacia la cámara
    private void AnimarYa(float t)
    {
        float escala, alpha = 1f, giro = 0f;

        if (t < 0.35f)
        {
            float p = t / 0.35f;
            escala = Mathf.LerpUnclamped(0.1f, 1.4f, EaseOutBack(p));
            giro = Mathf.Sin(p * Mathf.PI * 3f) * 10f * (1f - p);
        }
        else if (t < 0.65f)
        {
            escala = 1.4f;
        }
        else
        {
            float p = (t - 0.65f) / 0.35f;
            escala = Mathf.Lerp(1.4f, 4f, p * p);
            alpha = 1f - p;
        }

        Aplicar(escala, alpha, giro);
    }

    private void Aplicar(float escala, float alpha, float giro)
    {
        imagen.rectTransform.localScale = Vector3.one * escala;
        imagen.rectTransform.localRotation = Quaternion.Euler(0f, 0f, giro);
        imagen.color = new Color(1f, 1f, 1f, alpha);
    }

    // Se pasa un poco del destino y vuelve: da el efecto de rebote
    private static float EaseOutBack(float x)
    {
        const float c = 1.70158f;
        float y = x - 1f;
        return 1f + (c + 1f) * y * y * y + c * y * y;
    }

    private void LiberarJugador()
    {
        NetworkObject jugador = NetworkManager.Singleton.LocalClient?.PlayerObject;
        if (jugador != null && jugador.TryGetComponent(out PlayerTeleportHandler handler))
            handler.SetCongelado(false);
    }
}