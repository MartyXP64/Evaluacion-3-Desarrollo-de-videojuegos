using UnityEngine;
using UnityEngine.InputSystem;

public class CamaraTanque : MonoBehaviour
{
    [Header("Objetivos")]
    public Transform torretaSherman;          // Raíz M4A3(75)_Sherman
    public Transform puntoMiraArtillero;     // Objeto vacío frente al cañón

    [Header("Tercera Persona")]
    public float distancia = 8.5f;
    public float altura = 2.8f;
    public float suavizadoCamara = 12f;
    public float sensibilidadCamara = 0.1f;
    public float anguloMinimo = -20f;
    public float anguloMaximo = 45f;

    [Header("Zoom Artillero (Shift Izquierdo)")]
    public float fovNormal = 60f;
    public float fovZoomBase = 24f;
    public float fovZoomMaximo = 10f;
    public float velocidadZoom = 12f;
    public float sensibilidadMiraArtillero = 0.06f;

    [Header("Mouse Aim")]
    public float distanciaMaximaApuntado = 350f;
    public LayerMask capasColisionMira = ~0;

    private Camera cam;
    private float rotacionX;
    private float rotacionY = 14f;
    private float fovZoomActual;
    private bool estabaApuntando = false;

    public static bool estaApuntando { get; private set; }
    public static Vector3 puntoObjetivoMundo { get; private set; }

    void Start()
    {
        cam = GetComponent<Camera>();
        fovZoomActual = fovZoomBase;

        if (torretaSherman != null)
            rotacionX = torretaSherman.eulerAngles.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (Mouse.current == null || torretaSherman == null || Time.timeScale == 0f) return;

        estaApuntando = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

        // sincroniza el ángulo al entrar con Shift
        if (estaApuntando && !estabaApuntando && puntoMiraArtillero != null)
        {
            Vector3 dirActual = (puntoObjetivoMundo - puntoMiraArtillero.position).normalized;
            if (dirActual.sqrMagnitude > 0.001f)
            {
                Quaternion rotActual = Quaternion.LookRotation(dirActual);
                rotacionX = rotActual.eulerAngles.y;
                rotacionY = rotActual.eulerAngles.x > 180f ? rotActual.eulerAngles.x - 360f : rotActual.eulerAngles.x;
            }
        }
        estabaApuntando = estaApuntando;

        Vector2 delta = Mouse.current.delta.ReadValue();

        if (estaApuntando && puntoMiraArtillero != null)
        {
            // zoom con la rueda
            float rueda = Mouse.current.scroll.ReadValue().y * 0.05f;
            if (rueda != 0f)
                fovZoomActual = Mathf.Clamp(fovZoomActual - rueda * 15f, fovZoomMaximo, fovZoomBase);

            // más fino con más zoom
            float sensibilidad = sensibilidadMiraArtillero * (fovZoomActual / fovZoomBase);
            rotacionX += delta.x * sensibilidad;
            rotacionY = Mathf.Clamp(rotacionY - delta.y * sensibilidad, -25f, 15f);

            transform.position = puntoMiraArtillero.position;
            transform.rotation = Quaternion.Euler(rotacionY, rotacionX, 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovZoomActual, velocidadZoom * Time.deltaTime);
        }
        else
        {
            // cámara libre con el mouse
            rotacionX += delta.x * sensibilidadCamara;
            rotacionY = Mathf.Clamp(rotacionY - delta.y * sensibilidadCamara, anguloMinimo, anguloMaximo);

            Quaternion rotacion = Quaternion.Euler(rotacionY, rotacionX, 0f);
            Vector3 centroTanque = torretaSherman.position + Vector3.up * altura;
            Vector3 posicionDeseada = centroTanque - (rotacion * Vector3.forward * distancia);

            // no entrar al suelo
            float alturaMinima = torretaSherman.position.y + 1.2f;
            if (Terrain.activeTerrain != null)
                alturaMinima = Terrain.activeTerrain.SampleHeight(posicionDeseada) + Terrain.activeTerrain.transform.position.y + 1.5f;
            posicionDeseada.y = Mathf.Max(posicionDeseada.y, alturaMinima);

            transform.position = Vector3.Lerp(transform.position, posicionDeseada, suavizadoCamara * Time.deltaTime);
            transform.rotation = rotacion;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovNormal, velocidadZoom * Time.deltaTime);
        }

        // el objetivo es el centro de la pantalla
        CalcularImpactoMira(cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)));
    }

    void CalcularImpactoMira(Ray rayo)
    {
        RaycastHit[] golpes = Physics.RaycastAll(rayo, distanciaMaximaApuntado, capasColisionMira, QueryTriggerInteraction.Ignore);

        Vector3 punto = rayo.GetPoint(distanciaMaximaApuntado);
        float menor = float.MaxValue;

        foreach (RaycastHit golpe in golpes)
        {
            if (golpe.transform.root == torretaSherman.root) continue;
            if (golpe.distance < menor)
            {
                menor = golpe.distance;
                punto = golpe.point;
            }
        }

        puntoObjetivoMundo = punto;
    }
}
