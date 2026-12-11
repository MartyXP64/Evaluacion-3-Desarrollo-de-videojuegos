using UnityEngine;
using UnityEngine.InputSystem;

public class BombasOverlap : MonoBehaviour
{
    public float radioAlcanse = 10f;
    public float fuerzaDeEmpuje = 3f;
    public GameObject prefabExplosion;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            ExplosionDamage(transform.position, radioAlcanse);
            Instantiate(prefabExplosion, transform.position, Quaternion.identity);
        }
    }
    void ExplosionDamage(Vector3 center, float radius)
    {
        Collider[] hitColliders = Physics.OverlapSphere(center, radius);
        foreach (var hitCollider in hitColliders)
        {
            print(hitCollider.name);
            hitCollider.GetComponent<MeshRenderer>().material.color = Color.red;
            if (hitCollider != null)
            {
                Vector3 direction = hitCollider.transform.position - transform.position;
                float magnitude = direction.magnitude;


                hitCollider.GetComponent<Rigidbody>()
                .AddForce((direction * magnitude) * fuerzaDeEmpuje, ForceMode.Impulse);
            }
        }
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, radioAlcanse);
    }

}

