using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicaAleatoria : MonoBehaviour
{
    public AudioClip[] canciones;

    private AudioSource fuente;
    private int[] orden;
    private int posicion;
    private int ultima = -1;

    void Start()
    {
        fuente = GetComponent<AudioSource>();
        if (canciones == null || canciones.Length == 0) return;

        fuente.loop = false;
        fuente.Stop();

        Mezclar();
        SiguienteCancion();
    }

    void Update()
    {
        if (fuente == null || orden == null) return;

        // al terminar, pasa a la siguiente
        if (!fuente.isPlaying) SiguienteCancion();
    }

    void Mezclar()
    {
        orden = new int[canciones.Length];
        for (int i = 0; i < orden.Length; i++) orden[i] = i;

        for (int i = orden.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int temporal = orden[i];
            orden[i] = orden[j];
            orden[j] = temporal;
        }

        // no repite la última canción
        if (orden.Length > 1 && orden[0] == ultima)
        {
            int temporal = orden[0];
            orden[0] = orden[1];
            orden[1] = temporal;
        }

        posicion = 0;
    }

    void SiguienteCancion()
    {
        if (posicion >= orden.Length) Mezclar();

        ultima = orden[posicion];
        posicion++;

        fuente.clip = canciones[ultima];
        fuente.Play();
    }
}
