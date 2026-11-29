using UnityEngine;

// Placa eléctrica del piso (Nivel 3). Funciona en ciclo: apagada → aviso (parpadea y suelta
// chispas sueltas) → descarga (arcos azules). Durante la descarga, si el jugador está encima,
// recibe daño y un pequeño salto. Varias placas se desfasan con 'desfase' para no ir sincronizadas.
public class TrampaElectrica : MonoBehaviour
{
    private enum Fase { Apagada, Aviso, Activa }

    [Header("Ciclo (segundos)")]
    [SerializeField] private float tiempoApagada = 2.4f;
    [SerializeField] private float tiempoAviso = 0.8f;
    [SerializeField] private float tiempoActiva = 1.3f;
    [Tooltip("Corre el ciclo para que no todas las placas se activen al mismo tiempo")]
    [SerializeField] private float desfase;

    [Header("Daño")]
    [SerializeField] private float danio = 15f;
    [Tooltip("Mientras sigue encima, cada cuánto vuelve a dañar")]
    [SerializeField] private float intervaloDanio = 0.6f;
    [SerializeField] private float empujeVertical = 7f;
    [Tooltip("Zona que daña, relativa a este objeto (los pies del jugador sobre la placa)")]
    [SerializeField] private Vector2 zonaCentro = new Vector2(0f, 0.5f);
    [SerializeField] private Vector2 zonaTamano = new Vector2(2.4f, 1f);

    [Header("Aspecto")]
    [SerializeField] private SpriteRenderer placa;
    [SerializeField] private ParticleSystem arcos;
    [SerializeField] private ParticleSystem chispasAviso;
    [SerializeField] private Color colorActiva = new Color(0.65f, 0.95f, 1.6f);
    [SerializeField] private AudioClip sonidoDescarga;

    private Fase fase = Fase.Apagada;
    private float t;
    private float proximoDanio;

    private void Awake()
    {
        if (placa == null) placa = GetComponentInChildren<SpriteRenderer>();
        t = -desfase;
    }

    private void Update()
    {
        t += Time.deltaTime;
        float dur = fase == Fase.Apagada ? tiempoApagada : fase == Fase.Aviso ? tiempoAviso : tiempoActiva;
        if (t >= dur)
        {
            t -= dur;
            CambiarFase(fase == Fase.Apagada ? Fase.Aviso : fase == Fase.Aviso ? Fase.Activa : Fase.Apagada);
        }

        if (placa != null)
        {
            Color c = Color.white;
            if (fase == Fase.Aviso) c = Mathf.Repeat(t * 8f, 1f) > 0.5f ? Color.Lerp(Color.white, colorActiva, 0.6f) : Color.white;
            else if (fase == Fase.Activa) c = Color.Lerp(colorActiva, Color.white, Mathf.Repeat(t * 14f, 1f) * 0.4f);
            placa.color = c;
        }

        if (fase == Fase.Activa && Time.time >= proximoDanio) Danar();
    }

    private void CambiarFase(Fase nueva)
    {
        fase = nueva;
        if (chispasAviso != null)
        {
            if (nueva == Fase.Aviso) chispasAviso.Play(true);
            else chispasAviso.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        if (arcos != null)
        {
            if (nueva == Fase.Activa) arcos.Play(true);
            else arcos.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        if (nueva == Fase.Activa) SoundFX.Play(sonidoDescarga);
    }

    private void Danar()
    {
        Vector2 centro = (Vector2)transform.position + zonaCentro;
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(centro, zonaTamano, 0f))
        {
            if (!hit.CompareTag("Player")) continue;
            var hp = hit.GetComponent<PlayerHealth>();
            if (hp == null || hp.EstaMuerto) continue;
            hp.TakeDamage(danio);
            if (hit.attachedRigidbody != null)
                hit.attachedRigidbody.linearVelocity = new Vector2(hit.attachedRigidbody.linearVelocity.x, empujeVertical);
            CameraFollow.Shake(0.12f, 0.15f);
            proximoDanio = Time.time + intervaloDanio;
            return;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
        Gizmos.DrawWireCube((Vector2)transform.position + zonaCentro, zonaTamano);
    }
}
