#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class PlantarArboles
{
    const string carpeta = "Assets/Arboles";
    const int cantidad = 10000;
    const float espaciado = 6f;
    const float pendienteMax = 28f;
    const float umbralBosque = 0.52f;
    const float margenAgua = 2f;
    const int semilla = 777;

    [MenuItem("Herramientas/Plantar Árboles")]
    static void Plantar()
    {
        Terrain terreno = Terrain.activeTerrain;
        if (terreno == null)
        {
            Debug.LogWarning("No hay Terrain en la escena");
            return;
        }
        TerrainData datos = terreno.terrainData;

        GameObject[] prefabs = { ObtenerArbol("Pino", 0), ObtenerArbol("Abeto", 1), ObtenerArbol("Roble", 2) };
        TreePrototype[] protos = new TreePrototype[prefabs.Length];
        for (int i = 0; i < prefabs.Length; i++)
            protos[i] = new TreePrototype { prefab = prefabs[i] };
        datos.treePrototypes = protos;

        // zonas sin árboles (x, z, radio)
        List<Vector3> zonas = new List<Vector3>();

        foreach (PuntoCaptura punto in Object.FindObjectsByType<PuntoCaptura>(FindObjectsSortMode.None))
        {
            float radio = 15f;
            Collider col = punto.GetComponent<Collider>();
            if (col != null) radio += Mathf.Max(col.bounds.extents.x, col.bounds.extents.z);
            zonas.Add(new Vector3(punto.transform.position.x, punto.transform.position.z, radio));
        }

        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null && gm.puntosRespawnEnemigos != null)
        {
            foreach (Transform t in gm.puntosRespawnEnemigos)
                if (t != null) zonas.Add(new Vector3(t.position.x, t.position.z, 30f));
        }

        GameObject jugador = GameObject.FindGameObjectWithTag("Player");
        if (jugador != null)
            zonas.Add(new Vector3(jugador.transform.position.x, jugador.transform.position.z, 30f));

        // altura del agua
        float alturaAgua = float.MinValue;
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            bool esAgua = r.gameObject.name == "Plane" || r.gameObject.name == "Agua";
            if (r.sharedMaterial != null && r.sharedMaterial.shader != null)
                esAgua |= r.sharedMaterial.shader.name.ToLower().Contains("water");
            if (esAgua) alturaAgua = Mathf.Max(alturaAgua, r.bounds.center.y);
        }

        System.Random rnd = new System.Random(semilla);
        float ox = rnd.Next(0, 1000);
        float oy = rnd.Next(0, 1000);
        Vector3 origen = terreno.transform.position;

        HashSet<Vector2Int> ocupado = new HashSet<Vector2Int>();
        List<TreeInstance> lista = new List<TreeInstance>();

        for (int i = 0; i < cantidad * 10 && lista.Count < cantidad; i++)
        {
            float u = (float)rnd.NextDouble();
            float v = (float)rnd.NextDouble();
            float x = origen.x + u * datos.size.x;
            float z = origen.z + v * datos.size.z;

            float y = terreno.SampleHeight(new Vector3(x, 0f, z)) + origen.y;
            if (y < alturaAgua + margenAgua) continue;
            if (datos.GetSteepness(u, v) > pendienteMax) continue;
            if (EnZona(zonas, x, z)) continue;

            // bosques y árboles sueltos
            float bosque = Ruido(u * 6f + ox, v * 6f + oy);
            if (bosque < umbralBosque && rnd.NextDouble() > 0.03) continue;

            Vector2Int celda = new Vector2Int(Mathf.FloorToInt(x / espaciado), Mathf.FloorToInt(z / espaciado));
            if (!ocupado.Add(celda)) continue;

            double sorteo = rnd.NextDouble();
            TreeInstance arbol = new TreeInstance();
            arbol.prototypeIndex = sorteo < 0.45 ? 0 : (sorteo < 0.75 ? 1 : 2);
            arbol.position = new Vector3(u, 0f, v);
            arbol.widthScale = 0.8f + (float)rnd.NextDouble() * 0.5f;
            arbol.heightScale = arbol.widthScale * (0.9f + (float)rnd.NextDouble() * 0.2f);
            arbol.rotation = (float)rnd.NextDouble() * Mathf.PI * 2f;
            arbol.color = Color.white;
            arbol.lightmapColor = Color.white;
            lista.Add(arbol);
        }

        datos.SetTreeInstances(lista.ToArray(), true);
        terreno.treeDistance = 1500f;
        terreno.Flush();
        EditorUtility.SetDirty(datos);
        AssetDatabase.SaveAssets();
        Debug.Log("Árboles plantados: " + lista.Count);
    }

    static bool EnZona(List<Vector3> zonas, float x, float z)
    {
        foreach (Vector3 zona in zonas)
        {
            float dx = x - zona.x;
            float dz = z - zona.y;
            if (dx * dx + dz * dz < zona.z * zona.z) return true;
        }
        return false;
    }

    static float Ruido(float x, float y)
    {
        return 0.66f * Mathf.PerlinNoise(x, y) + 0.34f * Mathf.PerlinNoise(x * 2f, y * 2f);
    }

    // 0 pino, 1 abeto, 2 roble
    static GameObject ObtenerArbol(string nombre, int tipo)
    {
        if (!AssetDatabase.IsValidFolder(carpeta)) AssetDatabase.CreateFolder("Assets", "Arboles");

        string ruta = carpeta + "/" + nombre + ".prefab";
        GameObject existente = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (existente != null) return existente;

        Material tronco = ObtenerMaterial("MatTronco", new Color(0.33f, 0.21f, 0.1f));
        Material hojas = tipo == 2
            ? ObtenerMaterial("MatHojasRoble", new Color(0.2f, 0.42f, 0.12f))
            : ObtenerMaterial("MatHojasPino", new Color(0.07f, 0.28f, 0.12f));

        Malla malla = new Malla();
        System.Random rnd = new System.Random(tipo * 31 + 5);

        if (tipo == 0)
        {
            malla.Tronco(malla.tronco, 0f, 11f, 0.45f, 0.18f, 8, false);
            for (int k = 0; k < 5; k++)
                malla.Tronco(malla.copa, 3f + k * 2.4f, 3.6f, 3.4f - k * 0.62f, 0f, 8, true);
        }
        else if (tipo == 1)
        {
            malla.Tronco(malla.tronco, 0f, 12f, 0.4f, 0.15f, 8, false);
            for (int k = 0; k < 6; k++)
                malla.Tronco(malla.copa, 2.5f + k * 2.4f, 3.2f, 2.4f - k * 0.34f, 0f, 8, true);
        }
        else
        {
            malla.Tronco(malla.tronco, 0f, 6.5f, 0.55f, 0.3f, 8, false);
            malla.Esfera(malla.copa, new Vector3(0f, 8.5f, 0f), new Vector3(4.2f, 3.4f, 4.2f), 10, 7, rnd, 0.12f);
            malla.Esfera(malla.copa, new Vector3(2.2f, 7.4f, 1.2f), new Vector3(2.8f, 2.4f, 2.8f), 10, 7, rnd, 0.12f);
            malla.Esfera(malla.copa, new Vector3(-2f, 7.2f, -1.4f), new Vector3(3f, 2.5f, 3f), 10, 7, rnd, 0.12f);
            malla.Esfera(malla.copa, new Vector3(0.5f, 10.8f, -0.5f), new Vector3(2.6f, 2.2f, 2.6f), 10, 7, rnd, 0.12f);
        }

        Mesh mesh = malla.Crear(nombre);
        AssetDatabase.CreateAsset(mesh, carpeta + "/" + nombre + "_Malla.asset");

        GameObject go = new GameObject(nombre);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = new[] { tronco, hojas };

        CapsuleCollider cap = go.AddComponent<CapsuleCollider>();
        cap.radius = 0.45f;
        cap.height = 5f;
        cap.center = new Vector3(0f, 2.5f, 0f);

        PrefabUtility.SaveAsPrefabAsset(go, ruta);
        Object.DestroyImmediate(go);
        return AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
    }

    static Material ObtenerMaterial(string nombre, Color color)
    {
        string ruta = carpeta + "/" + nombre + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;

        Shader sombreado = Shader.Find("Universal Render Pipeline/Lit");
        if (sombreado == null) sombreado = Shader.Find("Standard");

        mat = new Material(sombreado);
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Smoothness", 0.1f);
        mat.SetFloat("_Cull", 0f);
        mat.enableInstancing = true;
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    class Malla
    {
        public List<Vector3> v = new List<Vector3>();
        public List<int> tronco = new List<int>();
        public List<int> copa = new List<int>();

        public void Tronco(List<int> tris, float y0, float alto, float r0, float r1, int lados, bool tapa)
        {
            int b = v.Count;
            for (int i = 0; i < lados; i++)
            {
                float a = i * Mathf.PI * 2f / lados;
                v.Add(new Vector3(Mathf.Cos(a) * r0, y0, Mathf.Sin(a) * r0));
            }
            for (int i = 0; i < lados; i++)
            {
                float a = i * Mathf.PI * 2f / lados;
                v.Add(new Vector3(Mathf.Cos(a) * r1, y0 + alto, Mathf.Sin(a) * r1));
            }
            for (int i = 0; i < lados; i++)
            {
                int s = (i + 1) % lados;
                int abajo0 = b + i;
                int abajo1 = b + s;
                int arriba0 = b + lados + i;
                int arriba1 = b + lados + s;
                tris.Add(abajo0); tris.Add(arriba0); tris.Add(abajo1);
                tris.Add(arriba0); tris.Add(arriba1); tris.Add(abajo1);
            }

            if (!tapa) return;

            int centro = v.Count;
            v.Add(new Vector3(0f, y0, 0f));
            int anillo = v.Count;
            for (int i = 0; i < lados; i++)
            {
                float a = i * Mathf.PI * 2f / lados;
                v.Add(new Vector3(Mathf.Cos(a) * r0, y0, Mathf.Sin(a) * r0));
            }
            for (int i = 0; i < lados; i++)
            {
                int s = (i + 1) % lados;
                tris.Add(centro); tris.Add(anillo + i); tris.Add(anillo + s);
            }
        }

        public void Esfera(List<int> tris, Vector3 centro, Vector3 radios, int segs, int anillos, System.Random rnd, float ruido)
        {
            int b = v.Count;
            for (int j = 0; j <= anillos; j++)
            {
                float theta = j * Mathf.PI / anillos;
                for (int i = 0; i < segs; i++)
                {
                    float phi = i * Mathf.PI * 2f / segs;
                    float k = 1f + ((float)rnd.NextDouble() - 0.5f) * 2f * ruido;
                    Vector3 p = new Vector3(
                        Mathf.Sin(theta) * Mathf.Cos(phi) * radios.x,
                        Mathf.Cos(theta) * radios.y,
                        Mathf.Sin(theta) * Mathf.Sin(phi) * radios.z);
                    v.Add(centro + p * k);
                }
            }
            for (int j = 0; j < anillos; j++)
            {
                for (int i = 0; i < segs; i++)
                {
                    int s = (i + 1) % segs;
                    int a = b + j * segs + i;
                    int c = b + j * segs + s;
                    int d = b + (j + 1) * segs + i;
                    int e = b + (j + 1) * segs + s;
                    tris.Add(a); tris.Add(c); tris.Add(d);
                    tris.Add(c); tris.Add(e); tris.Add(d);
                }
            }
        }

        public Mesh Crear(string nombre)
        {
            Mesh m = new Mesh();
            m.name = nombre;
            m.SetVertices(v);
            m.subMeshCount = 2;
            m.SetTriangles(tronco, 0);
            m.SetTriangles(copa, 1);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
#endif
