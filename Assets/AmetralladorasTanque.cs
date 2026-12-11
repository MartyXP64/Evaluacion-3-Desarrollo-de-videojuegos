using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class AmetralladoraTanque : MonoBehaviour
{
    [Header("Referencias")]
    public Transform puntoMG;           // Arrastra aquí M4A3(75)_Sherman_Muzzle_MG1 (o un Empty en su punta)
    public LineRenderer lineaTrazadora; // Opcional: otro LineRenderer más delgado para las balas

    [Header("VFX y Audio")]
    public ParticleSystem fogonazoMG;   // Opcional: fogonazo pequeño
    public GameObject impactoMGPrefab;  // Opcional: chispas pequeñas de impacto
    public AudioSource audioSource;
    public AudioClip sonidoMG;

    [Header("Configuración de Ráfaga")]
    public float alcance = 80f;
    public float daño = 5f;
    public float cadencia = 0.1f;       // Dispara 10 balas por segundo
    public float dispersion = 0.02f;    // Ligera imprecisión para que se sienta como ametralladora

    private float tiempoSiguienteBala = 0f;

    void Update()
    {
        var teclado = Keyboard.current;
        if (teclado == null) return;

        // Dispara en automático mientras mantienes presionado Espacio
        if (teclado.spaceKey.isPressed && Time.time >= tiempoSiguienteBala)
        {
            tiempoSiguienteBala = Time.time + cadencia;
            DispararRafaga();
        }
    }

    void DispararRafaga()
    {
        if (fogonazoMG != null) fogonazoMG.Play();

        if (audioSource != null && sonidoMG != null)
        {
            audioSource.PlayOneShot(sonidoMG);
        }

        // Calculamos la dirección con una pequeña dispersión aleatoria
        Vector3 direccion = puntoMG.forward;
        direccion.x += Random.Range(-dispersion, dispersion);
        direccion.y += Random.Range(-dispersion, dispersion);
        direccion.z += Random.Range(-dispersion, dispersion);

        RaycastHit hit;
        Vector3 puntoFinal = puntoMG.position + direccion.normalized * alcance;

        if (Physics.Raycast(puntoMG.position, direccion.normalized, out hit, alcance))
        {
            puntoFinal = hit.point;
            Debug.Log("MG impactó en: " + hit.collider.name);

            if (impactoMGPrefab != null)
            {
                GameObject chispas = Instantiate(impactoMGPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                Destroy(chispas, 1f);
            }

            // Aquí conectaremos el daño al enemigo igual que con el cañón
        }

        if (lineaTrazadora != null)
        {
            StartCoroutine(MostrarTrazadora(puntoMG.position, puntoFinal));
        }
    }

    IEnumerator MostrarTrazadora(Vector3 inicio, Vector3 fin)
    {
        lineaTrazadora.SetPosition(0, inicio);
        lineaTrazadora.SetPosition(1, fin);
        lineaTrazadora.enabled = true;

        yield return new WaitForSeconds(0.03f);

        lineaTrazadora.enabled = false;
    }
}