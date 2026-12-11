#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using TMPro;

public static class CrearZonaCaptura
{
    const string rutaMaterial = "Assets/MatZona.mat";

    [MenuItem("Herramientas/Crear Zona de Captura")]
    static void Crear()
    {
        if (Object.FindFirstObjectByType<PuntoCaptura>() != null)
        {
            Debug.LogWarning("Ya existe un PuntoCaptura en la escena");
            return;
        }

        var zona = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        zona.name = "PuntoCaptura";
        Undo.RegisterCreatedObjectUndo(zona, "Crear Zona de Captura");

        // posición
        Vector3 pos = Vector3.zero;
        if (SceneView.lastActiveSceneView != null) pos = SceneView.lastActiveSceneView.pivot;
        if (Terrain.activeTerrain != null)
            pos.y = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y + 0.1f;
        zona.transform.position = pos;
        zona.transform.localScale = new Vector3(30f, 0.1f, 30f);

        // trigger
        Object.DestroyImmediate(zona.GetComponent<Collider>());
        var caja = zona.AddComponent<BoxCollider>();
        caja.isTrigger = true;
        caja.size = new Vector3(1f, 30f, 1f);

        // material
        var render = zona.GetComponent<MeshRenderer>();
        render.sharedMaterial = ObtenerMaterial();
        render.shadowCastingMode = ShadowCastingMode.Off;

        // script
        var punto = zona.AddComponent<PuntoCaptura>();
        punto.renderizadorZona = render;
        punto.hudJugador = Object.FindFirstObjectByType<HUDTanque>();
        punto.disparoJugador = Object.FindFirstObjectByType<DisparoTanque>();

        var canvas = GameObject.Find("CanvasCaptura");
        if (canvas != null)
        {
            punto.barraCaptura = Buscar<Slider>(canvas.transform, "BarraCaptura");
            punto.textoEstadoZona = Buscar<TMP_Text>(canvas.transform, "TextoEstadoZona");
            punto.textoTemporizador = Buscar<TMP_Text>(canvas.transform, "TextoTemporizador");
            punto.textoReabastecimiento = Buscar<TMP_Text>(canvas.transform, "TextoReabastecimiento");
        }

        EditorSceneManager.MarkSceneDirty(zona.scene);
        Selection.activeGameObject = zona;
    }

    static Material ObtenerMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterial);
        if (mat != null) return mat;

        var sombreado = Shader.Find("Universal Render Pipeline/Unlit");
        if (sombreado == null) sombreado = Shader.Find("Sprites/Default");

        mat = new Material(sombreado);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", 5f);
        mat.SetFloat("_DstBlend", 10f);
        mat.SetFloat("_SrcBlendAlpha", 1f);
        mat.SetFloat("_DstBlendAlpha", 10f);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetShaderPassEnabled("ShadowCaster", false);
        mat.renderQueue = (int)RenderQueue.Transparent;
        mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.35f));

        AssetDatabase.CreateAsset(mat, rutaMaterial);
        AssetDatabase.SaveAssets();
        return mat;
    }

    static T Buscar<T>(Transform raiz, string nombre) where T : Component
    {
        var hijo = raiz.Find(nombre);
        if (hijo == null) return null;
        return hijo.GetComponent<T>();
    }
}
#endif
