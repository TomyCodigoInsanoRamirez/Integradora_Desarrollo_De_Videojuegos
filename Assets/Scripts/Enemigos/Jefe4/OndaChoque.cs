using System.Collections.Generic;
using UnityEngine;

// Onda de choque del pisotón del Destructor: corre a ras del piso hacia un lado.
// Se esquiva saltando. Se destruye al llegar al límite de la arena.
public class OndaChoque : MonoBehaviour
{
    private static readonly List<OndaChoque> todas = new List<OndaChoque>();

    [SerializeField] private float velocidad = 9f;
    [SerializeField] private float danio = 15f;
    [SerializeField] private Vector2 tamano = new Vector2(0.9f, 1.1f);
    [SerializeField] private Vector2 empuje = new Vector2(5f, 7f);

    private float direccion = 1f;
    private float limiteIzq = float.NegativeInfinity, limiteDer = float.PositiveInfinity;
    private bool golpeo;
    private bool terminando;

    private void OnEnable() => todas.Add(this);
    private void OnDisable() => todas.Remove(this);

    public void Lanzar(float dir, float izquierda, float derecha, float multVelocidad)
    {
        direccion = Mathf.Sign(dir);
        limiteIzq = izquierda;
        limiteDer = derecha;
        velocidad *= multVelocidad;
        Vector3 s = transform.localScale; s.x = Mathf.Abs(s.x) * direccion; transform.localScale = s;
    }

    private void Update()
    {
        if (terminando) return;
        transform.position += Vector3.right * direccion * velocidad * Time.deltaTime;
        if (!golpeo) Danar();
        float x = transform.position.x;
        if (x <= limiteIzq + 0.3f || x >= limiteDer - 0.3f) Terminar();
    }

    private void Danar()
    {
        Vector2 centro = (Vector2)transform.position + Vector2.up * tamano.y * 0.5f;
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(centro, tamano, 0f))
        {
            if (!hit.CompareTag("Player")) continue;
            var hp = hit.GetComponent<PlayerHealth>();
            if (hp == null || hp.EstaMuerto) continue;
            hp.TakeDamage(danio);
            if (hit.attachedRigidbody != null) hit.attachedRigidbody.linearVelocity = new Vector2(direccion * empuje.x, empuje.y);
            golpeo = true;
            return;
        }
    }

    // Deja de emitir y se destruye cuando terminan las partículas
    private void Terminar()
    {
        terminando = true;
        float resto = 0f;
        foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>())
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            resto = Mathf.Max(resto, ps.main.startLifetime.constantMax);
        }
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>()) sr.enabled = false;
        Destroy(gameObject, resto + 0.1f);
    }

    public static void DestruirTodas()
    {
        foreach (OndaChoque o in todas.ToArray()) if (o != null) Destroy(o.gameObject);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position + Vector3.up * tamano.y * 0.5f, tamano);
    }
}
