#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CargarCanciones
{
    const string carpeta = "Assets/War Thunder (Original Game Soundtrack) [Ground Forces, Vol. 1]";

    [MenuItem("Herramientas/Cargar Canciones en MusicaFondo")]
    static void Cargar()
    {
        GameObject musica = GameObject.Find("MusicaFondo");
        if (musica == null)
        {
            Debug.LogWarning("No existe MusicaFondo en la escena");
            return;
        }

        List<AudioClip> lista = new List<AudioClip>();
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { carpeta }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (ruta.Contains("Sound Effect")) continue;

            // streaming para no llenar la memoria
            AudioImporter importador = AssetImporter.GetAtPath(ruta) as AudioImporter;
            if (importador != null)
            {
                AudioImporterSampleSettings ajustes = importador.defaultSampleSettings;
                if (ajustes.loadType != AudioClipLoadType.Streaming)
                {
                    ajustes.loadType = AudioClipLoadType.Streaming;
                    importador.defaultSampleSettings = ajustes;
                    importador.SaveAndReimport();
                }
            }

            lista.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(ruta));
        }
        lista.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));

        MusicaAleatoria reproductor = musica.GetComponent<MusicaAleatoria>();
        if (reproductor == null) reproductor = Undo.AddComponent<MusicaAleatoria>(musica);

        Undo.RecordObject(reproductor, "Cargar canciones");
        reproductor.canciones = lista.ToArray();
        EditorUtility.SetDirty(reproductor);

        // el reproductor decide qué canción suena
        AudioSource fuente = musica.GetComponent<AudioSource>();
        if (fuente != null)
        {
            Undo.RecordObject(fuente, "Preparar AudioSource");
            fuente.playOnAwake = false;
            fuente.loop = false;
            fuente.clip = null;
            EditorUtility.SetDirty(fuente);
        }

        EditorSceneManager.MarkSceneDirty(musica.scene);
        Debug.Log("Canciones cargadas: " + lista.Count);
    }
}
#endif
