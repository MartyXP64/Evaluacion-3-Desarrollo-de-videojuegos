using UnityEngine;

public class TanqueEnemigo : MonoBehaviour
{
    [Header("Vida y Muerte")]
    public float vida = 100f;
    public GameObject explosionMuertePrefab;

    [Header("Movimiento del Chasis")]
    public float velocidadMovimiento = 4f;
    public float masa = 57000f;
    public float distanciaMinima = 18f;      // Se detiene a esta distancia para disparar

    [Header("Combate e IA")]
    public Transform torretaEnemiga;
    public Transform puntoDisparo;
    public GameObject balaFisicaPrefab;
    public float rangoDeteccion = 60f;
    public float velocidadGiro = 2f;
    public float tiempoEntreDisparos = 3f;
    public float velocidadBala = 30f;

    [Header("Asalto")]
    public float radioZona = 10f;            // Se detiene a esta distancia del centro de la zona

    private Transform jugador;
    private Transform zona;
    private FisicaTanque fisica;
    private Rigidbody rb;
    private float tiempoAtascado;
    private float tiempoDesatasco;
    private float giroDesatasco;
    private float proximoDisparo;
    private Collider[] collidersPropios;

    void Start()
    {
        GameObject objJugador = GameObject.FindGameObjectWithTag("Player");
        if (objJugador != null) jugador = objJugador.transform;

        PuntoCaptura punto = FindFirstObjectByType<PuntoCaptura>();
        if (punto != null) zona = punto.transform;

        rb = GetComponent<Rigidbody>();
        fisica = GetComponent<FisicaTanque>();
        if (fisica == null) fisica = gameObject.AddComponent<FisicaTanque>();
        fisica.masa = masa;
        fisica.velocidadAvance = velocidadMovimiento;

        collidersPropios = GetComponentsInChildren<Collider>();
        proximoDisparo = Time.time + Random.Range(1f, tiempoEntreDisparos);
    }

    void Update()
    {
        fisica.Mover(0f, 0f);

        if (jugador == null) return;

        float distancia = Vector3.Distance(transform.position, jugador.position);

        if (distancia <= rangoDeteccion)
        {
            ApuntarTorretaAlJugador();

            // Mover el chasis hacia el jugador si aún está lejos
            if (distancia > distanciaMinima)
            {
                MoverHacia(jugador.position);
            }

            if (Time.time >= proximoDisparo)
            {
                proximoDisparo = Time.time + tiempoEntreDisparos;
                DispararBalaFisica();
            }
        }
        else if (zona != null && Vector3.Distance(transform.position, zona.position) > radioZona)
        {
            MoverHacia(zona.position);
        }
    }

    void MoverHacia(Vector3 destino)
    {
        // desatasco: retrocede y rodea
        if (tiempoDesatasco > 0f)
        {
            tiempoDesatasco -= Time.deltaTime;
            bool retrocede = tiempoDesatasco > 2.5f;
            fisica.Mover(retrocede ? -1f : 1f, retrocede ? giroDesatasco : giroDesatasco * 0.5f);
            return;
        }

        Vector3 direccionChasis = destino - transform.position;
        direccionChasis.y = 0f;
        if (direccionChasis == Vector3.zero) return;

        float angulo = Vector3.SignedAngle(transform.forward, direccionChasis, Vector3.up);
        float giro = Mathf.Clamp(angulo / 30f, -1f, 1f);
        float avance = Mathf.Abs(angulo) < 60f ? 1f : 0f;

        // detecta si está atascado
        if (avance > 0f && rb.linearVelocity.magnitude < 0.3f) tiempoAtascado += Time.deltaTime;
        else tiempoAtascado = 0f;

        if (tiempoAtascado > 2f)
        {
            tiempoAtascado = 0f;
            tiempoDesatasco = 4f;
            giroDesatasco = Random.value > 0.5f ? 1f : -1f;
        }

        fisica.Mover(avance, giro);
    }

    void ApuntarTorretaAlJugador()
    {
        Transform piezaAGirar = torretaEnemiga != null ? torretaEnemiga : transform;
        Vector3 direccion = jugador.position - piezaAGirar.position;
        direccion.y = 0f;

        if (direccion != Vector3.zero)
        {
            Quaternion rotacionDeseada = Quaternion.LookRotation(direccion);
            piezaAGirar.rotation = Quaternion.Slerp(piezaAGirar.rotation, rotacionDeseada, velocidadGiro * Time.deltaTime);
        }
    }

    void DispararBalaFisica()
    {
        if (balaFisicaPrefab == null || puntoDisparo == null)
        {
            Debug.LogError("Falta asignar Bala Fisica Prefab o Punto Disparo en: " + gameObject.name, gameObject);
            return;
        }

        GameObject bala = Instantiate(balaFisicaPrefab, puntoDisparo.position, puntoDisparo.rotation);

        // Evita que la bala choque con el propio tanque enemigo al nacer
        Collider colBala = bala.GetComponent<Collider>();
        if (colBala != null)
        {
            foreach (Collider colPropio in collidersPropios)
            {
                Physics.IgnoreCollision(colBala, colPropio);
            }
        }

        Rigidbody rbBala = bala.GetComponent<Rigidbody>();
        if (rbBala != null)
        {
            rbBala.linearVelocity = puntoDisparo.forward * velocidadBala;
        }

        Destroy(bala, 4f);
    }

    public void RecibirDaño(float cantidad)
    {
        vida -= cantidad;

        if (vida <= 0f)
        {
            Morir();
        }
    }

    void Morir()
    {
        if (explosionMuertePrefab != null)
        {
            GameObject exp = Instantiate(explosionMuertePrefab, transform.position, Quaternion.identity);
            Destroy(exp, 3f);
        }

        Destroy(gameObject);
    }
}