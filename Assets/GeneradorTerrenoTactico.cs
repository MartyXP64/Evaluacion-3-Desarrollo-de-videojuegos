using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Terrain))]
public class GeneradorTerreno : MonoBehaviour
{
    [Header("Tamaño")]
    public int resolucion = 513;
    public float ancho = 2000f;
    public float largo = 2000f;
    public float altura = 150f;
    public int semilla = 1234;

    [Header("Relieve")]
    public float piso = 0.3f;
    public float escalaBase = 3f;
    public float fuerzaBase = 0.2f;
    public float escalaCrestas = 2.5f;
    public float fuerzaCrestas = 0.3f;
    public int colinas = 16;
    public float pendienteMax = 35f;
    public int iteraciones = 25;

    [Header("Río")]
    public bool hacerRio = true;
    public float anchoRio = 0.02f;
    public float anchoValle = 0.08f;
    public float valleProf = 0.08f;
    public float cauceProf = 0.06f;
    public int vados = 2;
    public float nivelAgua = 0.18f;
    public Material materialAgua;

    [Header("Zonas de inicio")]
    public Vector2 inicioA = new Vector2(0.5f, 0.12f);
    public Vector2 inicioB = new Vector2(0.5f, 0.88f);
    public float radioInicio = 0.1f;

    [Header("Capas")]
    public TerrainLayer pasto;
    public TerrainLayer tierra;
    public TerrainLayer roca;

    [Header("Árboles")]
    public GameObject[] arboles;
    public int cantidadArboles = 6000;
    public float umbralBosque = 0.55f;

    float[] desv = new float[12];

    [ContextMenu("Generar terreno")]
    public void Generar()
    {
        var terreno = GetComponent<Terrain>();
        var datos = terreno.terrainData;
        if (datos == null)
        {
            datos = new TerrainData();
            terreno.terrainData = datos;
        }
        var col = GetComponent<TerrainCollider>();
        if (col != null) col.terrainData = datos;

        datos.heightmapResolution = resolucion;
        datos.size = new Vector3(ancho, altura, largo);

        var rnd = new System.Random(semilla);
        for (int i = 0; i < desv.Length; i++) desv[i] = rnd.Next(0, 1000);

        // colinas
        var hx = new float[colinas];
        var hz = new float[colinas];
        var hr = new float[colinas];
        var ha = new float[colinas];
        for (int i = 0; i < colinas; i++)
        {
            hx[i] = 0.1f + (float)rnd.NextDouble() * 0.8f;
            hz[i] = 0.1f + (float)rnd.NextDouble() * 0.8f;
            hr[i] = 0.03f + (float)rnd.NextDouble() * 0.06f;
            ha[i] = 0.05f + (float)rnd.NextDouble() * 0.11f;
        }

        // vados
        var pv = new float[vados];
        for (int i = 0; i < vados; i++) pv[i] = 0.15f + (float)rnd.NextDouble() * 0.7f;
        float fase = (float)rnd.NextDouble() * 6.28f;

        int n = resolucion;
        var h = new float[n, n];

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)(n - 1);
                float v = y / (float)(n - 1);

                float b = Ruido(u * escalaBase + desv[0], v * escalaBase + desv[1], 5);
                float c = 1f - Mathf.Abs(2f * Ruido(u * escalaCrestas + desv[2], v * escalaCrestas + desv[3], 4) - 1f);
                c *= c;
                float zonaC = Suave(0.45f, 0.65f, Ruido(u * 1.5f + desv[4], v * 1.5f + desv[5], 2));
                float abierto = Mathf.Lerp(0.3f, 1f, Suave(0.4f, 0.6f, Ruido(u * 1.2f + desv[6], v * 1.2f + desv[7], 2)));

                float d = 1f;
                float cv = 0f;
                if (hacerRio)
                {
                    cv = 0.5f + 0.1f * Mathf.Sin(u * 8.17f + fase) + (Mathf.PerlinNoise(u * 3f + desv[8], 7.3f) - 0.5f) * 0.12f;
                    d = Mathf.Abs(v - cv);
                }
                float lejos = Mathf.Lerp(0.2f, 1f, Suave(0f, anchoValle * 1.5f, d));

                float val = piso + ((b - 0.5f) * fuerzaBase + c * fuerzaCrestas * zonaC) * abierto * lejos;

                for (int i = 0; i < colinas; i++)
                {
                    float dx = u - hx[i];
                    float dz = v - hz[i];
                    val += ha[i] * lejos * Mathf.Exp(-(dx * dx + dz * dz) / (2f * hr[i] * hr[i]));
                }

                // río
                if (hacerRio)
                {
                    float vado = 0f;
                    for (int i = 0; i < vados; i++)
                    {
                        float t = (u - pv[i]) / 0.04f;
                        vado = Mathf.Max(vado, Mathf.Exp(-t * t));
                    }
                    float valle = 1f - Suave(0f, anchoValle, d);
                    float cauce = 1f - Suave(0f, anchoRio, d);
                    val -= valle * valleProf * (1f - 0.5f * vado);
                    val -= cauce * cauceProf * (1f - 0.85f * vado);
                }

                // bordes
                float borde = 1f - Suave(0f, 0.1f, Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)));
                val += borde * 0.3f;

                // inicios
                float mA = 1f - Suave(radioInicio * 0.5f, radioInicio, Vector2.Distance(new Vector2(u, v), inicioA));
                float mB = 1f - Suave(radioInicio * 0.5f, radioInicio, Vector2.Distance(new Vector2(u, v), inicioB));
                val = Mathf.Lerp(val, piso + 0.03f, Mathf.Max(mA, mB));

                h[y, x] = Mathf.Clamp01(val);
            }
        }

        Erosionar(h, n);
        datos.SetHeights(0, 0, h);

        Pintar(datos);
        Plantar(datos);
        PonerAgua();

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(datos);
#endif
    }

    // erosión térmica
    void Erosionar(float[,] h, int n)
    {
        float maxDif = Mathf.Tan(pendienteMax * Mathf.Deg2Rad) * (ancho / (n - 1)) / altura;
        int[] ddx = { 1, -1, 0, 0 };
        int[] ddy = { 0, 0, 1, -1 };
        var cambio = new float[n, n];

        for (int it = 0; it < iteraciones; it++)
        {
            System.Array.Clear(cambio, 0, cambio.Length);
            for (int y = 1; y < n - 1; y++)
            {
                for (int x = 1; x < n - 1; x++)
                {
                    float c = h[y, x];
                    float total = 0f;
                    float mayor = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        float dif = c - h[y + ddy[k], x + ddx[k]];
                        if (dif > maxDif)
                        {
                            total += dif;
                            if (dif > mayor) mayor = dif;
                        }
                    }
                    if (total <= 0f) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        float dif = c - h[y + ddy[k], x + ddx[k]];
                        if (dif > maxDif)
                        {
                            float m = 0.5f * (mayor - maxDif) * (dif / total);
                            cambio[y + ddy[k], x + ddx[k]] += m;
                            cambio[y, x] -= m;
                        }
                    }
                }
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    h[y, x] += cambio[y, x];
        }
    }

    void Pintar(TerrainData datos)
    {
        if (pasto == null || tierra == null || roca == null) return;
        datos.terrainLayers = new[] { pasto, tierra, roca };

        int ar = datos.alphamapResolution;
        var mapa = new float[ar, ar, 3];
        for (int y = 0; y < ar; y++)
        {
            for (int x = 0; x < ar; x++)
            {
                float u = x / (float)(ar - 1);
                float v = y / (float)(ar - 1);
                float alt = datos.GetInterpolatedHeight(u, v) / altura;
                float pend = datos.GetSteepness(u, v);

                float wRoca = Suave(26f, 40f, pend);
                float wTierra = Suave(nivelAgua + 0.07f, nivelAgua + 0.01f, alt);
                wTierra = Mathf.Max(wTierra, Suave(0.62f, 0.7f, Mathf.PerlinNoise(u * 25f + desv[9], v * 25f + desv[10])) * 0.8f);
                wTierra *= 1f - wRoca;
                float wPasto = Mathf.Max(0.0001f, 1f - wRoca - wTierra);

                float s = wPasto + wTierra + wRoca;
                mapa[y, x, 0] = wPasto / s;
                mapa[y, x, 1] = wTierra / s;
                mapa[y, x, 2] = wRoca / s;
            }
        }
        datos.SetAlphamaps(0, 0, mapa);
    }

    void Plantar(TerrainData datos)
    {
        if (arboles == null || arboles.Length == 0)
        {
            datos.treeInstances = new TreeInstance[0];
            return;
        }

        var protos = new TreePrototype[arboles.Length];
        for (int i = 0; i < arboles.Length; i++)
            protos[i] = new TreePrototype { prefab = arboles[i] };
        datos.treePrototypes = protos;

        var lista = new List<TreeInstance>();
        var rnd = new System.Random(semilla + 1);
        for (int i = 0; i < cantidadArboles * 6 && lista.Count < cantidadArboles; i++)
        {
            float u = (float)rnd.NextDouble();
            float v = (float)rnd.NextDouble();

            float alt = datos.GetInterpolatedHeight(u, v) / altura;
            if (alt < nivelAgua + 0.04f || alt > 0.6f) continue;
            if (datos.GetSteepness(u, v) > 22f) continue;

            var p = new Vector2(u, v);
            if (Vector2.Distance(p, inicioA) < radioInicio * 0.9f) continue;
            if (Vector2.Distance(p, inicioB) < radioInicio * 0.9f) continue;

            float bosque = Ruido(u * 4f + desv[11], v * 4f + desv[0], 3);
            if (bosque < umbralBosque && rnd.NextDouble() > 0.04) continue;

            var t = new TreeInstance();
            t.prototypeIndex = rnd.Next(arboles.Length);
            t.position = new Vector3(u, 0f, v);
            t.widthScale = 0.8f + (float)rnd.NextDouble() * 0.5f;
            t.heightScale = t.widthScale;
            t.rotation = (float)rnd.NextDouble() * Mathf.PI * 2f;
            t.color = Color.white;
            t.lightmapColor = Color.white;
            lista.Add(t);
        }
        datos.SetTreeInstances(lista.ToArray(), true);
    }

    void PonerAgua()
    {
        if (!hacerRio || materialAgua == null) return;
        var t = transform.Find("Agua");
        if (t == null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "Agua";
            var cp = go.GetComponent<Collider>();
            if (cp != null) DestroyImmediate(cp);
            go.transform.SetParent(transform, false);
            t = go.transform;
        }
        t.localPosition = new Vector3(ancho * 0.5f, nivelAgua * altura, largo * 0.5f);
        t.localScale = new Vector3(ancho / 10f, 1f, largo / 10f);
        t.GetComponent<MeshRenderer>().sharedMaterial = materialAgua;
    }

    static float Ruido(float x, float y, int octavas)
    {
        float v = 0f, a = 0.5f, f = 1f, t = 0f;
        for (int i = 0; i < octavas; i++)
        {
            v += a * Mathf.PerlinNoise(x * f, y * f);
            t += a;
            a *= 0.5f;
            f *= 2f;
        }
        return v / t;
    }

    static float Suave(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }
}