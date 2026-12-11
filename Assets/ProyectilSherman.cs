using System.Collections.Generic;
using UnityEngine;

public class ProyectilSherman : MonoBehaviour
{
    public float tiempoVida = 6f;

    private bool esAP;
    private float daño;
    private float radioHE;
    private GameObject vfxImpacto;
    private AudioClip sonidoImpacto;
    private Rigidbody rb;
    private bool yaImpacto = false;

    public void Configurar(GameObject tirador, bool municionAP, float velocidad, float cantidadDaño, float radioExplosion, GameObject prefabVFX, AudioClip clipImpacto)
    {
        esAP = municionAP;
        daño = cantidadDaño;
        radioHE = radioExplosion;
        vfxImpacto = prefabVFX;
        sonidoImpacto = clipImpacto;

        rb = GetComponent<Rigidbody>();

        // Ignorar todos los colliders de la raíz del Sherman para no explotar al salir del cañón
        Collider miCollider = GetComponent<Collider>();
        if (miCollider != null && tirador != null)
        {
            foreach (Collider col in tirador.transform.root.GetComponentsInChildren<Collider>())
            {
                Physics.IgnoreCollision(miCollider, col);
            }
        }

        rb.linearVelocity = transform.forward * velocidad;
        Destroy(gameObject, tiempoVida);
    }

    void FixedUpdate()
    {
        if (rb != null && rb.linearVelocity.sqrMagnitude > 0.1f)
        {
            transform.rotation = Quaternion.LookRotation(rb.linearVelocity);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (yaImpacto) return;
        yaImpacto = true;

        ContactPoint contacto = collision.contacts[0];
        Debug.Log($"[BalaSherman] Impactó contra: {collision.collider.name} (Raíz: {collision.transform.root.name})");

        if (vfxImpacto != null)
        {
            GameObject efecto = Instantiate(vfxImpacto, contacto.point, Quaternion.LookRotation(contacto.normal));
            Destroy(efecto, 2.5f);
        }

        if (sonidoImpacto != null)
        {
            GameManager.ReproducirExplosion3D(sonidoImpacto, contacto.point, 0.9f);
        }

        if (esAP)
        {
            TanqueEnemigo enemigo = collision.transform.root.GetComponentInChildren<TanqueEnemigo>();
            if (enemigo != null)
            {
                enemigo.RecibirDaño(daño);
                Debug.Log($"[BalaSherman] Impacto AP exitoso: -{daño} HP a {enemigo.name}");
            }
        }
        else
        {
            HashSet<TanqueEnemigo> enemigosGolpeados = new HashSet<TanqueEnemigo>();
            Collider[] afectados = Physics.OverlapSphere(contacto.point, radioHE);

            foreach (Collider col in afectados)
            {
                if (col.transform.root.CompareTag("Player")) continue;

                TanqueEnemigo enemigo = col.transform.root.GetComponentInChildren<TanqueEnemigo>();
                if (enemigo != null && enemigosGolpeados.Add(enemigo))
                {
                    enemigo.RecibirDaño(daño);
                    Debug.Log($"[BalaSherman] Explosión HE exitosa: -{daño} HP a {enemigo.name}");
                }
            }
        }

        Destroy(gameObject);
    }
}