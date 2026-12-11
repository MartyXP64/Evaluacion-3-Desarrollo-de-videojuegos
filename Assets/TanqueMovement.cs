using UnityEngine;
using UnityEngine.InputSystem; // Importante para el nuevo sistema

[RequireComponent(typeof(Rigidbody))]
public class MovimientoTanque : MonoBehaviour
{
    private FisicaTanque fisica;

    void Awake()
    {
        fisica = GetComponent<FisicaTanque>();
        if (fisica == null) fisica = gameObject.AddComponent<FisicaTanque>();
    }

    void Update()
    {
        var teclado = Keyboard.current;
        if (teclado == null)
        {
            fisica.Mover(0f, 0f);
            return;
        }

        float avance = 0f;
        float giro = 0f;

        // Avanzar / Retroceder (W/S o Flechas)
        if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) avance += 1f;
        if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) avance -= 1f;

        // Girar (A/D o Flechas)
        if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) giro += 1f;
        if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) giro -= 1f;

        fisica.Mover(avance, giro);
    }
}
