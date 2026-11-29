using UnityEngine;

// Punto débil de un jefe (el círculo rojo de la frente de ADO-342). Es lo único que recibe las
// balas del jugador: le pasa el daño al jefe, que decide si está expuesto o no.
[RequireComponent(typeof(Collider2D))]
public class PuntoDebilJefe : MonoBehaviour, IDamageable
{
    [SerializeField] private JefeADO342 jefe;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (jefe == null) jefe = GetComponentInParent<JefeADO342>();
    }

    public void TakeDamage(float amount)
    {
        if (jefe != null) jefe.RecibirEnFrente(amount);
    }
}
