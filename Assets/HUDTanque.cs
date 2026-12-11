using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class HUDTanque : MonoBehaviour
{
    [Header("Referencias del Tanque")]
    public DisparoTanque disparoTanque; // Arrastra aquí el objeto que tiene DisparoTanque

    [Header("Vida del Jugador")]
    public float vidaMaxima = 100f;
    public float vidaActual = 100f;
    public Slider barraVida;

    [Header("UI de Munición y Recarga")]
    public Slider barraRecarga;
    public TextMeshProUGUI textoMunicion;
    public TextMeshProUGUI textoTipoBala;

    [Header("Reparar (Q)")]
    public int cargasReparacion = 10;
    public float porcentajeInicial = 0.4f;   // Primera reparación: 40% de la vida máxima
    public float factorReduccion = 0.8f;     // Cada reparación cura el 80% de la anterior
    public TextMeshProUGUI textoReparacion;

    private int reparacionesUsadas = 0;

    void Start()
    {
        vidaActual = vidaMaxima;
        if (barraVida != null)
        {
            barraVida.maxValue = vidaMaxima;
            barraVida.value = vidaActual;
        }

        CrearTextoReparacion();
    }

    void Update()
    {
        // 1. Actualizar barra de vida
        if (barraVida != null)
        {
            barraVida.value = vidaActual;
        }

        // reparar con Q
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) Reparar();
        ActualizarTextoReparacion();

        if (disparoTanque == null) return;

        // 2. Actualizar barra de recarga (0 a 1)
        if (barraRecarga != null)
        {
            barraRecarga.value = disparoTanque.ObtenerProgresoRecarga();
        }

        // 3. Actualizar texto de cantidad de munición
        if (textoMunicion != null)
        {
            textoMunicion.text = $"AP: {disparoTanque.municionAP}  |  HE: {disparoTanque.municionHE}";
        }

        // 4. Actualizar texto del tipo de bala actual y estado de recarga
        if (textoTipoBala != null)
        {
            string estado = disparoTanque.ObtenerProgresoRecarga() >= 1f ? "LISTO" : "RECARGANDO...";
            textoTipoBala.text = $"[{disparoTanque.balaActual}] - {estado}";
        }
    }

    float CuracionSiguiente()
    {
        return vidaMaxima * porcentajeInicial * Mathf.Pow(factorReduccion, reparacionesUsadas);
    }

    void Reparar()
    {
        if (Time.timeScale == 0f || vidaActual <= 0f) return;
        if (reparacionesUsadas >= cargasReparacion || vidaActual >= vidaMaxima) return;

        vidaActual = Mathf.Min(vidaActual + CuracionSiguiente(), vidaMaxima);
        reparacionesUsadas++;
    }

    void ActualizarTextoReparacion()
    {
        if (textoReparacion == null) return;

        int restantes = cargasReparacion - reparacionesUsadas;
        if (restantes <= 0)
            textoReparacion.text = "REPARAR [Q]: SIN CARGAS";
        else
            textoReparacion.text = $"REPARAR [Q]: {restantes}  (+{Mathf.RoundToInt(CuracionSiguiente())})";
    }

    // si no hay texto asignado, lo crea sobre la barra de recarga
    void CrearTextoReparacion()
    {
        if (textoReparacion != null || barraVida == null) return;

        RectTransform barra = barraVida.GetComponent<RectTransform>();
        GameObject objeto = new GameObject("TextoReparacion", typeof(RectTransform));
        objeto.transform.SetParent(barra.parent, false);

        RectTransform rt = objeto.GetComponent<RectTransform>();
        rt.anchorMin = barra.anchorMin;
        rt.anchorMax = barra.anchorMax;
        rt.pivot = barra.pivot;
        rt.anchoredPosition = barra.anchoredPosition + new Vector2(0f, 65f);
        rt.sizeDelta = new Vector2(350f, 40f);

        textoReparacion = objeto.AddComponent<TextMeshProUGUI>();
        textoReparacion.alignment = TextAlignmentOptions.Center;
        textoReparacion.raycastTarget = false;

        if (textoMunicion != null)
        {
            textoReparacion.font = textoMunicion.font;
            textoReparacion.fontSize = textoMunicion.fontSize;
            textoReparacion.color = textoMunicion.color;
        }
        else
        {
            textoReparacion.fontSize = 22f;
        }
    }
}