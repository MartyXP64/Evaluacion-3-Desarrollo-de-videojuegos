using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PuntoCaptura : MonoBehaviour
{
    [Header("Configuración de Captura")]
    public float velocidadCaptura = 15f;          // % por segundo al capturar
    public int bonoPorCapturar = 500;             // Puntaje extra al llegar al 100%
    public float puntosPasivosPorSegundo = 10f;   // Puntos por segundo mientras esté controlada

    [Header("Rey de la Colina")]
    public float tiempoParaGanar = 60f;
    public float tiempoParaPerder = 30f;
    public TMP_Text textoTemporizador;

    [Header("Reabastecimiento en Zona Controlada")]
    public HUDTanque hudJugador;
    public DisparoTanque disparoJugador;
    public float vidaMaximaJugador = 100f;
    public float velocidadReparacion = 8f;        // HP recuperados por segundo
    public float intervaloReabastecimiento = 3f;  // Segundos para recuperar +1 AP y +1 HE
    public int maxMunicionAP = 20;
    public int maxMunicionHE = 15;

    [Header("Referencias UI (Opcional)")]
    public Slider barraCaptura;                   // Slider de 0 a 100
    public TMP_Text textoEstadoZona;
    public TMP_Text textoReabastecimiento;

    [Header("Feedback Visual en el Suelo")]
    public Renderer renderizadorZona;
    public Color colorNeutral = new Color(1f, 1f, 1f, 0.35f);
    public Color colorJugador = new Color(0.1f, 0.8f, 0.2f, 0.45f);
    public Color colorEnemigo = new Color(0.9f, 0.15f, 0.15f, 0.45f);
    public Color colorDisputa = new Color(1f, 0.7f, 0.1f, 0.5f);

    private bool jugadorDentro = false;
    private HashSet<TanqueEnemigo> enemigosDentro = new HashSet<TanqueEnemigo>();

    private float progresoCaptura = 0f;
    private bool bonoEntregado = false;
    private float acumuladorPuntosPasivos = 0f;
    private float temporizadorMunicion = 0f;
    private float tiempoJugador = 0f;
    private float tiempoEnemigo = 0f;
    private GameManager gameManager;

    void Start()
    {
        gameManager = FindFirstObjectByType<GameManager>();
        if (renderizadorZona == null) renderizadorZona = GetComponent<Renderer>();

        if (barraCaptura != null)
        {
            barraCaptura.minValue = 0f;
            barraCaptura.maxValue = 100f;
            barraCaptura.value = 0f;
        }

        if (textoReabastecimiento != null)
            textoReabastecimiento.gameObject.SetActive(false);
    }

    void Update()
    {
        enemigosDentro.RemoveWhere(e => e == null);

        bool hayEnemigos = enemigosDentro.Count > 0;
        string estadoTexto = "ZONA A: NEUTRAL";
        Color colorObjetivo = colorNeutral;
        bool reabasteciendoAhora = false;

        // 1. Captura y disputa
        if (jugadorDentro && hayEnemigos)
        {
            estadoTexto = "¡ZONA A EN DISPUTA!";
            colorObjetivo = colorDisputa;
        }
        else if (jugadorDentro && !hayEnemigos)
        {
            progresoCaptura = Mathf.MoveTowards(progresoCaptura, 100f, velocidadCaptura * Time.deltaTime);
            colorObjetivo = colorJugador;

            if (progresoCaptura >= 100f)
            {
                estadoTexto = "ZONA A CONTROLADA";
                if (!bonoEntregado)
                {
                    bonoEntregado = true;
                    if (gameManager != null) gameManager.SumarPuntaje(bonoPorCapturar);
                }
            }
            else
            {
                estadoTexto = $"CAPTURANDO ZONA A... {Mathf.RoundToInt(Mathf.Max(0f, progresoCaptura))}%";
            }
        }
        else if (!jugadorDentro && hayEnemigos)
        {
            progresoCaptura = Mathf.MoveTowards(progresoCaptura, -100f, velocidadCaptura * Time.deltaTime);
            colorObjetivo = colorEnemigo;

            if (progresoCaptura < 50f) bonoEntregado = false;

            estadoTexto = progresoCaptura <= -100f
                ? "ZONA A TOMADA POR ENEMIGO"
                : "ENEMIGO CAPTURANDO ZONA A...";
        }
        else
        {
            if (progresoCaptura >= 100f)
            {
                estadoTexto = "ZONA A CONTROLADA";
                colorObjetivo = colorJugador;
            }
            else if (progresoCaptura <= -100f)
            {
                estadoTexto = "ZONA A TOMADA POR ENEMIGO";
                colorObjetivo = colorEnemigo;
            }
        }

        // 2. Ventajas estratégicas al controlar la zona
        if (progresoCaptura >= 100f && !hayEnemigos)
        {
            acumuladorPuntosPasivos += puntosPasivosPorSegundo * Time.deltaTime;
            if (acumuladorPuntosPasivos >= 1f)
            {
                int puntosEnteros = Mathf.FloorToInt(acumuladorPuntosPasivos);
                acumuladorPuntosPasivos -= puntosEnteros;
                if (gameManager != null) gameManager.SumarPuntaje(puntosEnteros);
            }

            if (jugadorDentro)
            {
                reabasteciendoAhora = ReabastecerSherman();
            }
        }

        // 3. Rey de la colina
        string textoTiempo = "";
        if (progresoCaptura >= 100f && !hayEnemigos)
        {
            tiempoJugador += Time.deltaTime;
            textoTiempo = $"MANTÉN LA ZONA: {Mathf.CeilToInt(tiempoParaGanar - tiempoJugador)} s";
        }
        else if (progresoCaptura <= -100f && !jugadorDentro)
        {
            tiempoEnemigo += Time.deltaTime;
            textoTiempo = $"ZONA ENEMIGA: {Mathf.CeilToInt(tiempoParaPerder - tiempoEnemigo)} s";
        }

        if (gameManager != null)
        {
            if (tiempoJugador >= tiempoParaGanar) gameManager.TerminarPorZona(true);
            else if (tiempoEnemigo >= tiempoParaPerder) gameManager.TerminarPorZona(false);
        }

        // 4. Visual y HUD
        if (textoTemporizador != null)
            textoTemporizador.text = textoTiempo;

        if (renderizadorZona != null)
            renderizadorZona.material.color = Color.Lerp(renderizadorZona.material.color, colorObjetivo, 8f * Time.deltaTime);

        if (barraCaptura != null)
            barraCaptura.value = Mathf.Clamp(progresoCaptura, 0f, 100f);

        if (textoEstadoZona != null)
            textoEstadoZona.text = estadoTexto;

        if (textoReabastecimiento != null)
            textoReabastecimiento.gameObject.SetActive(reabasteciendoAhora);
    }

    bool ReabastecerSherman()
    {
        bool necesitoAlgo = false;

        if (hudJugador != null && hudJugador.vidaActual < vidaMaximaJugador)
        {
            hudJugador.vidaActual = Mathf.Min(hudJugador.vidaActual + velocidadReparacion * Time.deltaTime, vidaMaximaJugador);
            necesitoAlgo = true;
        }

        if (disparoJugador != null && (disparoJugador.municionAP < maxMunicionAP || disparoJugador.municionHE < maxMunicionHE))
        {
            necesitoAlgo = true;
            temporizadorMunicion += Time.deltaTime;

            if (temporizadorMunicion >= intervaloReabastecimiento)
            {
                temporizadorMunicion = 0f;
                if (disparoJugador.municionAP < maxMunicionAP) disparoJugador.municionAP++;
                if (disparoJugador.municionHE < maxMunicionHE) disparoJugador.municionHE++;
            }
        }
        else
        {
            temporizadorMunicion = 0f;
        }

        return necesitoAlgo;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.transform.root.CompareTag("Player"))
        {
            jugadorDentro = true;
            return;
        }

        TanqueEnemigo enemigo = other.GetComponentInParent<TanqueEnemigo>();
        if (enemigo != null)
        {
            enemigosDentro.Add(enemigo);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.transform.root.CompareTag("Player"))
        {
            jugadorDentro = false;
            return;
        }

        TanqueEnemigo enemigo = other.GetComponentInParent<TanqueEnemigo>();
        if (enemigo != null)
        {
            enemigosDentro.Remove(enemigo);
        }
    }
}