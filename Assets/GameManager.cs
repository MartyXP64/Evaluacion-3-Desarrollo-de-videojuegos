using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Referencias Principales")]
    public HUDTanque hudJugador;
    public GameObject panelVictoria;
    public GameObject panelDerrota;

    [Header("Sistema de 3 Oleadas y Respawn")]
    public GameObject prefabPanzerEnemigo;       // Prefab del Panzer VI
    public Transform[] puntosRespawnEnemigos;    // Objetos vacíos donde aparecerán las oleadas
    public int totalOleadas = 3;
    public int enemigosInicialesOleada = 3;      // Oleada 1: 3, Oleada 2: 4, Oleada 3: 5
    public float tiempoEntreOleadas = 3f;

    [Header("Puntaje y UI (Opcional)")]
    public int puntosPorPanzer = 250;
    public TMP_Text textoOleada;
    public TMP_Text textoPuntaje;
    public TMP_Text textoPuntajeFinalVictoria;
    public TMP_Text textoPuntajeFinalDerrota;

    private int oleadaActual = 1;
    private int puntajeActual = 0;
    private int enemigosVivosAnteriores = 0;
    private bool generandoOleada = false;
    private bool juegoTerminado = false;

    void Start()
    {
        Time.timeScale = 1f;
        if (panelVictoria != null) panelVictoria.SetActive(false);
        if (panelDerrota != null) panelDerrota.SetActive(false);

        int enemigosEnEscena = FindObjectsByType<TanqueEnemigo>(FindObjectsSortMode.None).Length;

        // Si no hay enemigos puestos a mano en la escena, genera la Oleada 1 automáticamente
        if (enemigosEnEscena == 0 && PuedeGenerarOleadas())
        {
            GenerarEnemigosOleada(enemigosInicialesOleada);
        }

        enemigosVivosAnteriores = FindObjectsByType<TanqueEnemigo>(FindObjectsSortMode.None).Length;
        ActualizarHUD();
    }

    void Update()
    {
        if (juegoTerminado) return;

        // 1. Derrota: la vida del jugador llega a 0
        if (hudJugador != null && hudJugador.vidaActual <= 0f)
        {
            TerminarJuego(false);
            return;
        }

        // 2. Conteo de enemigos vivos y asignación automática de puntaje por baja
        int enemigosVivos = FindObjectsByType<TanqueEnemigo>(FindObjectsSortMode.None).Length;
        if (enemigosVivos < enemigosVivosAnteriores)
        {
            int bajas = enemigosVivosAnteriores - enemigosVivos;
            puntajeActual += bajas * puntosPorPanzer;
            ActualizarHUD();
        }
        enemigosVivosAnteriores = enemigosVivos;

        // 3. Avance de oleadas o Victoria final
        if (enemigosVivos == 0 && !generandoOleada)
        {
            if (PuedeGenerarOleadas() && oleadaActual < totalOleadas)
            {
                StartCoroutine(PasarASiguienteOleada());
            }
            else
            {
                TerminarJuego(true);
            }
        }
    }

    bool PuedeGenerarOleadas()
    {
        return prefabPanzerEnemigo != null && puntosRespawnEnemigos != null && puntosRespawnEnemigos.Length > 0;
    }

    IEnumerator PasarASiguienteOleada()
    {
        generandoOleada = true;
        oleadaActual++;
        ActualizarHUD();

        yield return new WaitForSeconds(tiempoEntreOleadas);

        int cantidadAGenerar = enemigosInicialesOleada + (oleadaActual - 1);
        GenerarEnemigosOleada(cantidadAGenerar);

        enemigosVivosAnteriores = FindObjectsByType<TanqueEnemigo>(FindObjectsSortMode.None).Length;
        generandoOleada = false;
    }

    void GenerarEnemigosOleada(int cantidad)
    {
        for (int i = 0; i < cantidad; i++)
        {
            Transform punto = puntosRespawnEnemigos[i % puntosRespawnEnemigos.Length];
            Vector3 offset = new Vector3((i / puntosRespawnEnemigos.Length) * 10f, 0f, 0f);
            Vector3 posSpawn = punto.position + offset;

            // Ajusta la altura Y al relieve exacto del terreno para evitar que aparezcan enterrados o volando
            if (Terrain.activeTerrain != null)
            {
                posSpawn.y = Terrain.activeTerrain.SampleHeight(posSpawn) + Terrain.activeTerrain.transform.position.y + 0.5f;
            }

            Instantiate(prefabPanzerEnemigo, posSpawn, punto.rotation);
        }
    }

    // Llamado por PuntoCaptura.cs al capturar o mantener la zona estratégica
    public void SumarPuntaje(int cantidad)
    {
        if (juegoTerminado) return;
        puntajeActual += cantidad;
        ActualizarHUD();
    }

    // Llamado por PuntoCaptura.cs al ganar o perder la zona
    public void TerminarPorZona(bool victoria)
    {
        if (juegoTerminado) return;
        TerminarJuego(victoria);
    }

    void ActualizarHUD()
    {
        if (textoOleada != null)
            textoOleada.text = $"OLEADA: {oleadaActual} / {totalOleadas}";

        if (textoPuntaje != null)
            textoPuntaje.text = $"PUNTAJE: {puntajeActual}";
    }

    void TerminarJuego(bool victoria)
    {
        juegoTerminado = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;

        if (victoria && panelVictoria != null)
        {
            if (textoPuntajeFinalVictoria != null)
                textoPuntajeFinalVictoria.text = $"PUNTAJE FINAL: {puntajeActual}";
            panelVictoria.SetActive(true);
        }
        else if (!victoria && panelDerrota != null)
        {
            if (textoPuntajeFinalDerrota != null)
                textoPuntajeFinalDerrota.text = $"PUNTAJE FINAL: {puntajeActual}";
            panelDerrota.SetActive(true);
        }
    }

    public void ReiniciarNivel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Audio espacial 3D para impactos de proyectil y explosiones de tanques
    public static void ReproducirExplosion3D(AudioClip clip, Vector3 posicion, float volumen = 1f)
    {
        if (clip == null) return;

        GameObject objAudio = new GameObject("AudioExplosionTemp");
        objAudio.transform.position = posicion;

        AudioSource fuente = objAudio.AddComponent<AudioSource>();
        fuente.clip = clip;
        fuente.volume = volumen;
        fuente.spatialBlend = 1f;
        fuente.minDistance = 30f;
        fuente.maxDistance = 400f;
        fuente.rolloffMode = AudioRolloffMode.Linear;
        fuente.pitch = Random.Range(0.9f, 1.1f);

        fuente.Play();
        Destroy(objAudio, clip.length + 0.1f);
    }
}