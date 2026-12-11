using UnityEngine;

public class BalaEnemiga : MonoBehaviour
{
    public float daño = 20f;

    void OnCollisionEnter(Collision colision)
    {
        // Revisa si el objeto golpeado o su objeto raíz tiene el Tag "Player"
        if (colision.gameObject.CompareTag("Player") || colision.transform.root.CompareTag("Player"))
        {
            HUDTanque hud = FindFirstObjectByType<HUDTanque>();
            if (hud != null)
            {
                hud.vidaActual -= daño;
                if (hud.vidaActual < 0) hud.vidaActual = 0;
                Debug.Log("¡Jugador impactado! Vida restante: " + hud.vidaActual);
            }
        }

        Destroy(gameObject);
    }
}