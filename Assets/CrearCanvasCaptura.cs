#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class CrearCanvasCaptura
{
    [MenuItem("Herramientas/Crear Canvas Punto de Captura")]
    static void Crear()
    {
        if (GameObject.Find("CanvasCaptura") != null)
        {
            Debug.LogWarning("Ya existe CanvasCaptura en la escena");
            return;
        }

        var raiz = new GameObject("CanvasCaptura", typeof(Canvas), typeof(CanvasScaler));
        Undo.RegisterCreatedObjectUndo(raiz, "Crear Canvas Captura");

        var canvas = raiz.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var escala = raiz.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;

        var estado = CrearTexto(raiz.transform, "TextoEstadoZona", "ZONA A: NEUTRAL", 30f, Color.white, new Vector2(0f, -20f), new Vector2(700f, 40f), true);
        var barra = CrearBarra(raiz.transform, new Vector2(0f, -68f), new Vector2(500f, 22f));
        var temporizador = CrearTexto(raiz.transform, "TextoTemporizador", "", 26f, new Color(1f, 0.85f, 0.2f), new Vector2(0f, -98f), new Vector2(700f, 36f), true);

        var reabastecimiento = CrearTexto(raiz.transform, "TextoReabastecimiento", "REABASTECIENDO...", 32f, new Color(0.2f, 0.9f, 0.3f), new Vector2(0f, 120f), new Vector2(700f, 44f), false);
        reabastecimiento.gameObject.SetActive(false);

        var punto = Object.FindFirstObjectByType<PuntoCaptura>();
        if (punto != null)
        {
            Undo.RecordObject(punto, "Asignar UI de captura");
            punto.barraCaptura = barra;
            punto.textoEstadoZona = estado;
            punto.textoTemporizador = temporizador;
            punto.textoReabastecimiento = reabastecimiento;
            EditorUtility.SetDirty(punto);
        }
        else
        {
            Debug.LogWarning("No hay PuntoCaptura en la escena, asigna la UI a mano");
        }

        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Selection.activeGameObject = raiz;
    }

    static TextMeshProUGUI CrearTexto(Transform padre, string nombre, string texto, float tamano, Color color, Vector2 pos, Vector2 medida, bool arriba)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);

        var rt = go.GetComponent<RectTransform>();
        float ancla = arriba ? 1f : 0f;
        rt.anchorMin = new Vector2(0.5f, ancla);
        rt.anchorMax = new Vector2(0.5f, ancla);
        rt.pivot = new Vector2(0.5f, ancla);
        rt.anchoredPosition = pos;
        rt.sizeDelta = medida;

        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = texto;
        t.fontSize = tamano;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.raycastTarget = false;
        return t;
    }

    static Slider CrearBarra(Transform padre, Vector2 pos, Vector2 medida)
    {
        var go = new GameObject("BarraCaptura", typeof(RectTransform), typeof(Slider));
        go.transform.SetParent(padre, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = medida;

        var fondo = new GameObject("Fondo", typeof(RectTransform), typeof(Image));
        fondo.transform.SetParent(go.transform, false);
        Estirar(fondo.GetComponent<RectTransform>());
        var imgFondo = fondo.GetComponent<Image>();
        imgFondo.color = new Color(0f, 0f, 0f, 0.6f);
        imgFondo.raycastTarget = false;

        var area = new GameObject("AreaRelleno", typeof(RectTransform));
        area.transform.SetParent(go.transform, false);
        Estirar(area.GetComponent<RectTransform>());

        var relleno = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        relleno.transform.SetParent(area.transform, false);
        Estirar(relleno.GetComponent<RectTransform>());
        var imgRelleno = relleno.GetComponent<Image>();
        imgRelleno.color = new Color(0.1f, 0.8f, 0.2f);
        imgRelleno.raycastTarget = false;

        var barra = go.GetComponent<Slider>();
        barra.fillRect = relleno.GetComponent<RectTransform>();
        barra.direction = Slider.Direction.LeftToRight;
        barra.minValue = 0f;
        barra.maxValue = 100f;
        barra.value = 0f;
        barra.interactable = false;
        barra.transition = Selectable.Transition.None;
        return barra;
    }

    static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
#endif
