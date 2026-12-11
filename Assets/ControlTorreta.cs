using UnityEngine;

public class ControlTorreta : MonoBehaviour
{
    [Header("Piezas del Sherman")]
    public Transform torreta;
    public Transform canon;

    [Header("Velocidades de Giro")]
    public float velocidadGiroTorreta = 55f;
    public float velocidadElevacionCanon = 35f;

    [Header("Límites del Sherman M4A3(75)")]
    public float elevacionMaxima = 25f;
    public float depresionMaxima = 10f; // Ponlo positivo aquí; el código lo convierte a -10° automáticamente

    private float anguloCanonActual = 0f;

    void Update()
    {
        if (torreta == null) return;

        Vector3 objetivo = CamaraTanque.puntoObjetivoMundo;

        // 1. Giro horizontal de la torreta hacia el punto 3D del mouse
        Vector3 dirHorizontal = objetivo - torreta.position;
        Vector3 dirLocalTorreta = transform.InverseTransformDirection(dirHorizontal);
        dirLocalTorreta.y = 0f;

        if (dirLocalTorreta.sqrMagnitude > 0.001f)
        {
            Quaternion rotacionObjetivo = Quaternion.LookRotation(dirLocalTorreta);
            torreta.localRotation = Quaternion.RotateTowards(
                torreta.localRotation,
                rotacionObjetivo,
                velocidadGiroTorreta * Time.deltaTime
            );
        }

        // 2. Elevación y depresión del cañón hacia el punto 3D del mouse
        if (canon != null)
        {
            Vector3 dirCanon = (objetivo - canon.position).normalized;
            Vector3 dirLocalCanon = torreta.InverseTransformDirection(dirCanon);

            float anguloDeseado = -Mathf.Asin(Mathf.Clamp(dirLocalCanon.y, -1f, 1f)) * Mathf.Rad2Deg;
            anguloDeseado = Mathf.Clamp(anguloDeseado, -Mathf.Abs(elevacionMaxima), Mathf.Abs(depresionMaxima));

            anguloCanonActual = Mathf.MoveTowards(
                anguloCanonActual,
                anguloDeseado,
                velocidadElevacionCanon * Time.deltaTime
            );

            canon.localEulerAngles = new Vector3(anguloCanonActual, 0f, 0f);
        }
    }
}