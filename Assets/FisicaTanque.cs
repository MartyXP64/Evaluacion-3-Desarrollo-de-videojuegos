using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FisicaTanque : MonoBehaviour
{
    [Header("Peso")]
    public float masa = 30000f;
    public float bajarCentroMasa = 0.5f;
    public float frenadoRotacion = 3f;

    [Header("Movimiento")]
    public float velocidadAvance = 8f;
    public float velocidadReversa = 4f;
    public float aceleracion = 2.5f;
    public float frenado = 6f;
    public float agarreLateral = 10f;
    public float velocidadGiro = 40f;
    public float aceleracionGiro = 150f;

    [Header("Estabilidad")]
    public float fuerzaEstabilidad = 8f;
    public float pendienteMaxima = 35f;
    public float anchoMedio = 1.3f;
    public float largoMedio = 3f;
    public float alturaRayo = 2.5f;
    public float distanciaSuelo = 6f;

    private Rigidbody rb;
    private float avance;
    private float giro;
    private bool enSuelo;
    private Vector3 normalSuelo = Vector3.up;
    private RaycastHit[] golpes = new RaycastHit[8];
    private Vector3[] puntos = new Vector3[4];
    private Vector3[] normales = new Vector3[4];

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        rb.mass = masa;
        rb.ResetCenterOfMass();
        rb.centerOfMass += Vector3.down * bajarCentroMasa;
        rb.angularDamping = frenadoRotacion;
        rb.maxAngularVelocity = 2.5f;
        rb.maxDepenetrationVelocity = 2f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        // sin rebote y poca fricción
        PhysicsMaterial materialFisico = new PhysicsMaterial("Tanque");
        materialFisico.dynamicFriction = 0.1f;
        materialFisico.staticFriction = 0.1f;
        materialFisico.bounciness = 0f;
        materialFisico.frictionCombine = PhysicsMaterialCombine.Minimum;
        materialFisico.bounceCombine = PhysicsMaterialCombine.Minimum;

        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.sharedMaterial = materialFisico;
    }

    public void Mover(float entradaAvance, float entradaGiro)
    {
        avance = Mathf.Clamp(entradaAvance, -1f, 1f);
        giro = Mathf.Clamp(entradaGiro, -1f, 1f);
    }

    void FixedUpdate()
    {
        DetectarSuelo();

        if (enSuelo)
        {
            // avance con aceleración limitada
            Vector3 dir = Vector3.ProjectOnPlane(transform.forward, normalSuelo).normalized;
            float objetivo = avance >= 0f ? avance * velocidadAvance : avance * velocidadReversa;
            float actual = Vector3.Dot(rb.linearVelocity, dir);

            bool acelerando = avance != 0f && (Mathf.Abs(actual) < 0.1f || Mathf.Sign(objetivo) == Mathf.Sign(actual));
            float limite = acelerando ? aceleracion : frenado;
            float acel = Mathf.Clamp((objetivo - actual) / Time.fixedDeltaTime, -limite, limite);
            rb.AddForce(dir * acel, ForceMode.Acceleration);

            // ayuda para subir pendientes
            if (Vector3.Angle(normalSuelo, Vector3.up) <= pendienteMaxima)
                rb.AddForce(-Vector3.ProjectOnPlane(Physics.gravity, normalSuelo), ForceMode.Acceleration);

            // sin deslizar de lado
            Vector3 lateral = Vector3.Project(rb.linearVelocity, transform.right);
            rb.AddForce(-lateral * agarreLateral, ForceMode.Acceleration);

            // giro con aceleración limitada
            float objetivoGiro = giro * velocidadGiro * Mathf.Deg2Rad;
            float giroActual = Vector3.Dot(rb.angularVelocity, transform.up);
            float limiteGiro = aceleracionGiro * Mathf.Deg2Rad;
            float acelGiro = Mathf.Clamp((objetivoGiro - giroActual) / Time.fixedDeltaTime, -limiteGiro, limiteGiro);
            rb.AddTorque(transform.up * acelGiro, ForceMode.Acceleration);
        }

        // evita volcarse
        Vector3 arriba = enSuelo ? normalSuelo : Vector3.up;
        rb.AddTorque(Vector3.Cross(transform.up, arriba) * fuerzaEstabilidad, ForceMode.Acceleration);
    }

    // 4 rayos en las esquinas del tanque
    void DetectarSuelo()
    {
        int total = 0;
        Vector3 suma = Vector3.zero;

        for (int i = 0; i < 4; i++)
        {
            float lado = (i % 2 == 0) ? -1f : 1f;
            float frente = (i < 2) ? 1f : -1f;
            Vector3 desfase = transform.right * lado * anchoMedio + transform.forward * frente * largoMedio;

            if (LanzarRayo(transform.position + desfase, out puntos[i], out normales[i]))
            {
                total++;
                suma += normales[i];
            }
        }

        enSuelo = total > 0;
        normalSuelo = enSuelo ? suma.normalized : Vector3.up;

        // con los 4 puntos se calcula la inclinación del suelo
        if (total == 4)
        {
            Vector3 eje = (puntos[0] + puntos[1]) - (puntos[2] + puntos[3]);
            Vector3 ancho = (puntos[1] + puntos[3]) - (puntos[0] + puntos[2]);
            Vector3 normal = Vector3.Cross(eje, ancho).normalized;
            if (normal.y < 0f) normal = -normal;
            normalSuelo = normal;
        }
    }

    bool LanzarRayo(Vector3 origen, out Vector3 punto, out Vector3 normal)
    {
        punto = origen;
        normal = Vector3.up;

        int cantidad = Physics.RaycastNonAlloc(origen + Vector3.up * alturaRayo, Vector3.down, golpes, distanciaSuelo, ~0, QueryTriggerInteraction.Ignore);

        bool encontrado = false;
        float menor = float.MaxValue;
        for (int i = 0; i < cantidad; i++)
        {
            if (golpes[i].rigidbody == rb) continue;
            if (golpes[i].normal.y < 0.5f) continue;
            if (golpes[i].distance < menor)
            {
                menor = golpes[i].distance;
                punto = golpes[i].point;
                normal = golpes[i].normal;
                encontrado = true;
            }
        }
        return encontrado;
    }
}
