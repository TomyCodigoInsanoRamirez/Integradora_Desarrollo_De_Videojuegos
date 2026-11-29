using UnityEngine;

// Prensa con púas del piso (Nivel 4). La barra con púas sube y baja en ciclo:
// arriba (se puede pasar por debajo) → aviso (tiembla y la luz parpadea) → golpe → abajo → sube despacio.
// Si el jugador está debajo cuando golpea, recibe daño y lo empuja hacia afuera.
// Los vástagos (pistones) se estiran con la barra: son sprites en modo Tiled.
public class TrampaPrensa : MonoBehaviour
{
    private enum Fase { Arriba, Aviso, Bajando, Abajo, Subiendo }

    [Header("Piezas")]
    [SerializeField] private Transform barra;
    [SerializeField] private SpriteRenderer spriteBarra;
    [SerializeField] private SpriteRenderer[] vastagos;
    [Tooltip("Altura local (en el objeto raíz) donde el vástago se une a la barra cuando está abajo")]
    [SerializeField] private float unionVastago = 1.2f;

    [Header("Recorrido")]
    [Tooltip("Cuánto sube la barra sobre su posición de golpe")]
    [SerializeField] private float elevacion = 2.7f;

    [Header("Ciclo (segundos)")]
    [SerializeField] private float tiempoArriba = 2.2f;
    [SerializeField] private float tiempoAviso = 0.6f;
    [SerializeField] private float tiempoBajada = 0.12f;
    [SerializeField] private float tiempoAbajo = 0.6f;
    [SerializeField] private float tiempoSubida = 1.1f;
    [SerializeField] private float desfase;

    [Header("Daño")]
    [SerializeField] private float danio = 25f;
    [SerializeField] private Vector2 empuje = new Vector2(7f, 6f);
    [Tooltip("Zona bajo la barra, relativa a este objeto")]
    [SerializeField] private Vector2 zonaCentro = new Vector2(0f, 1.2f);
    [SerializeField] private Vector2 zonaTamano = new Vector2(3f, 2.4f);
    [SerializeField] private ParticleSystem polvo;
    [SerializeField] private AudioClip sonidoGolpe;

    [Header("Sonido según la distancia a la cámara")]
    [SerializeField] private float volumenMaximo = 0.8f;
    [Tooltip("Hasta esta distancia (en X) suena al volumen máximo (más o menos media pantalla)")]
    [SerializeField] private float distanciaVolumenMaximo = 6f;
    [Tooltip("A partir de esta distancia ya no suena")]
    [SerializeField] private float distanciaSilencio = 16f;

    private Fase fase = Fase.Arriba;
    private float t;
    private float barraY0;
    private bool golpeo;

    private void Awake()
    {
        if (barra != null) barraY0 = barra.localPosition.y;
        if (spriteBarra == null && barra != null) spriteBarra = barra.GetComponent<SpriteRenderer>();
        t = -desfase;
        Aplicar(1f);
    }

    private void Update()
    {
        t += Time.deltaTime;
        float dur = Duracion(fase);
        if (t >= dur) { t -= dur; Siguiente(); }

        float k;   // 1 = arriba, 0 = abajo
        switch (fase)
        {
            case Fase.Bajando: k = 1f - Mathf.Clamp01(t / tiempoBajada); break;
            case Fase.Abajo: k = 0f; break;
            case Fase.Subiendo: k = Mathf.SmoothStep(0f, 1f, t / tiempoSubida); break;
            default: k = 1f; break;
        }
        Aplicar(k);

        if (spriteBarra != null)
            spriteBarra.color = fase == Fase.Aviso && Mathf.Repeat(t * 10f, 1f) > 0.5f ? new Color(1f, 0.6f, 0.55f) : Color.white;

        if ((fase == Fase.Abajo && t < 0.15f) || (fase == Fase.Bajando && t > tiempoBajada * 0.5f)) Danar();
    }

    private float Duracion(Fase f) => f switch
    {
        Fase.Arriba => tiempoArriba,
        Fase.Aviso => tiempoAviso,
        Fase.Bajando => tiempoBajada,
        Fase.Abajo => tiempoAbajo,
        _ => tiempoSubida,
    };

    private void Siguiente()
    {
        fase = fase switch
        {
            Fase.Arriba => Fase.Aviso,
            Fase.Aviso => Fase.Bajando,
            Fase.Bajando => Fase.Abajo,
            Fase.Abajo => Fase.Subiendo,
            _ => Fase.Arriba,
        };
        if (fase == Fase.Bajando) golpeo = false;
        if (fase == Fase.Abajo)
        {
            if (polvo != null) polvo.Play(true);
            float distancia = Camera.main != null ? Mathf.Abs(Camera.main.transform.position.x - transform.position.x) : 0f;
            // El golpe se oye más fuerte cuanto más cerca está la prensa; lejos no suena
            float volumen = volumenMaximo * (1f - Mathf.InverseLerp(distanciaVolumenMaximo, distanciaSilencio, distancia));
            if (volumen > 0.01f) SoundFX.Play(sonidoGolpe, volumen);
            // Solo sacude la cámara si la prensa está cerca de la pantalla
            if (distancia < 12f) CameraFollow.Shake(0.12f, 0.15f);
        }
    }

    // Coloca la barra y estira los vástagos
    private void Aplicar(float k)
    {
        if (barra == null) return;
        float y = barraY0 + elevacion * k;
        Vector3 p = barra.localPosition; p.y = y; barra.localPosition = p;
        if (vastagos == null) return;
        foreach (SpriteRenderer v in vastagos)
        {
            if (v == null) continue;
            float alto = (unionVastago + elevacion * k) - v.transform.localPosition.y;
            float escala = Mathf.Max(0.0001f, v.transform.localScale.y);
            v.size = new Vector2(v.size.x, Mathf.Max(0.05f, alto / escala));
        }
    }

    private void Danar()
    {
        if (golpeo) return;
        Vector2 centro = (Vector2)transform.position + zonaCentro;
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(centro, zonaTamano, 0f))
        {
            if (!hit.CompareTag("Player")) continue;
            var hp = hit.GetComponent<PlayerHealth>();
            if (hp == null || hp.EstaMuerto) continue;
            hp.TakeDamage(danio);
            float lado = hit.transform.position.x >= transform.position.x ? 1f : -1f;
            if (hit.attachedRigidbody != null) hit.attachedRigidbody.linearVelocity = new Vector2(lado * empuje.x, empuje.y);
            golpeo = true;
            return;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.8f);
        Gizmos.DrawWireCube((Vector2)transform.position + zonaCentro, zonaTamano);
    }
}
