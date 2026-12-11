using UnityEngine;
using UnityEngine.UI;

public class MiraTanque : MonoBehaviour
{
    [Header("Referencias")]
    public Transform puntoDisparo;      // Arrastra aquí tu PuntoDisparo (la punta del cañón)
    public RectTransform crosshairUI;   // Arrastra aquí la imagen Crosshair del Canvas
    public Camera camaraPrincipal;      // Arrastra aquí tu Main Camera

    [Header("Configuración")]
    public float alcanceMaximo = 100f;
    public Color colorNormal = Color.green;
    public Color colorEnemigo = Color.red;

    private Image imagenMira;

    void Start()
    {
        if (camaraPrincipal == null) camaraPrincipal = Camera.main;
        if (crosshairUI != null) imagenMira = crosshairUI.GetComponent<Image>();

        // punto central
        Canvas lienzo = crosshairUI != null ? crosshairUI.GetComponentInParent<Canvas>() : null;
        if (lienzo != null)
        {
            GameObject punto = new GameObject("PuntoCentro", typeof(RectTransform), typeof(Image));
            punto.transform.SetParent(lienzo.transform, false);

            RectTransform rt = punto.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(6f, 6f);

            punto.GetComponent<Image>().raycastTarget = false;
        }
    }

    void LateUpdate()
    {
        if (puntoDisparo == null || crosshairUI == null || camaraPrincipal == null) return;

        RaycastHit hit;
        Vector3 puntoObjetivo;

        // Proyectamos hacia donde apunta realmente el cañón del Sherman
        if (Physics.Raycast(puntoDisparo.position, puntoDisparo.forward, out hit, alcanceMaximo, ~0, QueryTriggerInteraction.Ignore))
        {
            puntoObjetivo = hit.point;

            // Cambiar de color a rojo si estás apuntando a un tanque enemigo
            if (imagenMira != null)
            {
                bool apuntaEnemigo = hit.collider.GetComponentInParent<TanqueEnemigo>() != null;
                imagenMira.color = apuntaEnemigo ? colorEnemigo : colorNormal;
            }
        }
        else
        {
            puntoObjetivo = puntoDisparo.position + puntoDisparo.forward * alcanceMaximo;
            if (imagenMira != null) imagenMira.color = colorNormal;
        }

        // Convertimos ese punto 3D a posición 2D en la pantalla
        Vector3 posicionPantalla = camaraPrincipal.WorldToScreenPoint(puntoObjetivo);

        // Ocultar si por algún motivo queda detrás de la cámara
        crosshairUI.gameObject.SetActive(posicionPantalla.z > 0f);
        crosshairUI.position = posicionPantalla;
    }
}