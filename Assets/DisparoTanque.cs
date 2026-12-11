using UnityEngine;
using UnityEngine.InputSystem;

public class DisparoTanque : MonoBehaviour
{
    public enum TipoBala { AP, HE }

    [Header("Tipo de Munición (Teclas 1 y 2)")]
    public TipoBala balaActual = TipoBala.AP;
    public int municionAP = 20;
    public int municionHE = 15;

    [Header("Referencias")]
    public Transform puntoDisparo;
    public GameObject prefabBala;          // Arrastra aquí tu Prefab BalaSherman

    [Header("VFX")]
    public ParticleSystem fogonazoVFX;
    public GameObject impactoAPPrefab;
    public GameObject impactoHEPrefab;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip sonidoDisparo;
    public AudioClip sonidoImpacto;

    [Header("Configuración del Cañón")]
    public float velocidadBalaAP = 140f;   // Tiro tenso a larga distancia
    public float velocidadBalaHE = 95f;    // Más caída balística
    public float tiempoRecarga = 1.5f;

    [Header("Estadísticas de Munición")]
    public float dañoAP = 50f;
    public float dañoHE = 35f;
    public float radioExplosionHE = 6f;

    private float tiempoSiguienteDisparo = 0f;

    void Update()
    {
        var teclado = Keyboard.current;
        var mouse = Mouse.current;

        if (teclado != null)
        {
            if (teclado.digit1Key.wasPressedThisFrame) balaActual = TipoBala.AP;
            else if (teclado.digit2Key.wasPressedThisFrame) balaActual = TipoBala.HE;
        }

        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Time.time >= tiempoSiguienteDisparo)
        {
            if (balaActual == TipoBala.AP && municionAP > 0)
            {
                municionAP--;
                tiempoSiguienteDisparo = Time.time + tiempoRecarga;
                Disparar();
            }
            else if (balaActual == TipoBala.HE && municionHE > 0)
            {
                municionHE--;
                tiempoSiguienteDisparo = Time.time + tiempoRecarga;
                Disparar();
            }
            else
            {
                Debug.Log("¡Sin munición " + balaActual + "!");
            }
        }
    }

    public float ObtenerProgresoRecarga()
    {
        if (Time.time >= tiempoSiguienteDisparo) return 1f;
        float tiempoRestante = tiempoSiguienteDisparo - Time.time;
        return 1f - (tiempoRestante / tiempoRecarga);
    }

    void Disparar()
    {
        if (fogonazoVFX != null) fogonazoVFX.Play();
        if (audioSource != null && sonidoDisparo != null)
        {
            audioSource.pitch = Random.Range(0.95f, 1.05f);
            audioSource.PlayOneShot(sonidoDisparo);
        }

        if (prefabBala == null || puntoDisparo == null)
        {
            Debug.LogError("[DisparoTanque] Falta asignar 'Prefab Bala' o 'Punto Disparo' en el Inspector del Sherman.");
            return;
        }

        GameObject balaObj = Instantiate(prefabBala, puntoDisparo.position, puntoDisparo.rotation);
        ProyectilSherman proyectil = balaObj.GetComponent<ProyectilSherman>();

        if (proyectil != null)
        {
            bool esAP = (balaActual == TipoBala.AP);
            float velocidad = esAP ? velocidadBalaAP : velocidadBalaHE;
            float daño = esAP ? dañoAP : dañoHE;
            GameObject vfxImpacto = esAP ? impactoAPPrefab : impactoHEPrefab;

            proyectil.Configurar(gameObject, esAP, velocidad, daño, radioExplosionHE, vfxImpacto, sonidoImpacto);
            Debug.Log($"[DisparoTanque] Bala disparada desde {puntoDisparo.position} hacia {puntoDisparo.forward}");
        }
        else
        {
            Debug.LogError("[DisparoTanque] El prefab BalaSherman NO tiene el script ProyectilSherman añadido.");
        }
    }
}