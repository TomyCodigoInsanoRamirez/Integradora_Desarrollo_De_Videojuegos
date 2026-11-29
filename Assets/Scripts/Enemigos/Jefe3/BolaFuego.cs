using System.Collections.Generic;
using UnityEngine;

// Bola de fuego del Robot Lanzallamas: cae en arco; si toca al jugador lo daña, si llega al piso deja un charco.
[RequireComponent(typeof(Rigidbody2D))]
public class BolaFuego : MonoBehaviour
{
    private static readonly List<BolaFuego> todas = new List<BolaFuego>();

    [SerializeField] private float danio = 12f;
    [SerializeField] private float radio = 0.45f;
    [SerializeField] private GameObject prefabCharco;
    [SerializeField] private GameObject prefabImpacto;

    private Rigidbody2D rb;
    private float sueloY;
    private float duracionCharco = 3f;
    private bool terminado;

    private void Awake() => rb = GetComponent<Rigidbody2D>();
    private void OnEnable() => todas.Add(this);
    private void OnDisable() => todas.Remove(this);

    public void Lanzar(Vector2 velocidad, float suelo, float charco)
    {
        rb.linearVelocity = velocidad;
        sueloY = suelo;
        duracionCharco = charco;
        Destroy(gameObject, 6f);   // por si nunca llega al piso
    }

    private void FixedUpdate()
    {
        if (terminado) return;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(rb.position, radio))
        {
            if (!hit.CompareTag("Player")) continue;
            var hp = hit.GetComponent<PlayerHealth>();
            if (hp == null || hp.EstaMuerto) continue;
            hp.TakeDamage(danio);
            Terminar(false);
            return;
        }
        if (rb.linearVelocity.y < 0f && rb.position.y <= sueloY + 0.15f) Terminar(true);
    }

    private void Terminar(bool enPiso)
    {
        terminado = true;
        Vector3 p = transform.position;
        if (prefabImpacto != null) Instantiate(prefabImpacto, p, Quaternion.identity);
        if (enPiso && prefabCharco != null)
        {
            var c = Instantiate(prefabCharco, new Vector3(p.x, sueloY, 0f), Quaternion.identity).GetComponent<CharcoFuego>();
            if (c != null) c.Configurar(duracionCharco);
        }
        Destroy(gameObject);
    }

    public static void DestruirTodas()
    {
        foreach (BolaFuego b in todas.ToArray()) if (b != null) Destroy(b.gameObject);
    }
}
