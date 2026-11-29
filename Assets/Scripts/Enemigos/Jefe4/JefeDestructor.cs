using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Jefe del Nivel 4: "Destructor" (versión provisional sobre una imagen fija; la bola de demolición
// y la cadena son piezas aparte para poder lanzarla; lo demás se anima por código).
// Estados: Inactivo → Idle/Caminar → Ataque (Bolazo / Barrido / Pisotón) → Atascado → Muerte.
//   - Bolazo: echa la bola hacia atrás (aviso) y la lanza en arco hacia el jugador. Al caer sacude
//     todo y daña alrededor; la bola queda ATASCADA un momento y el jefe recibe más daño.
//   - Barrido: gira la bola alrededor suyo. Hay que alejarse.
//   - Pisotón: se agacha (aviso), salta y al caer suelta ondas de choque por el piso hacia los dos
//     lados. Se esquivan saltando.
// Fase 2 (50%): alarma, tinte rojo, más velocidad, dos bolazos seguidos y doble pisotón.
// Al 20%: blindaje roto (+25% daño).
[RequireComponent(typeof(Rigidbody2D))]
public class JefeDestructor : JefeBase
{
    public enum Estado { Inactivo, Idle, Caminar, Ataque, Atascado, Alarma, Muerte }
    private enum TipoAtaque { Ninguno, Bolazo, Barrido, Pisoton }

    [Header("Nombre (barra de vida)")]
    [SerializeField] private string nombre = "Destructor";

    [Header("Vida")]
    [Tooltip("Una bala del jugador hace 10. 320 = 32 balas")]
    [SerializeField] private float vidaMaxima = 320f;
    [SerializeField] private float multiplicadorAtascado = 1.5f;
    [SerializeField] private float multiplicadorExplosiones = 1f;

    [Header("Fases")]
    [Range(0f, 1f)] [SerializeField] private float umbralFase2 = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float umbralBlindajeRoto = 0.2f;
    [SerializeField] private float multiplicadorBlindajeRoto = 1.25f;
    [SerializeField] private float multiplicadorVelocidadFase2 = 1.3f;
    [SerializeField] private float multiplicadorCooldownFase2 = 0.7f;
    [SerializeField] private Color tinteFase2 = new Color(1f, 0.55f, 0.45f);
    [SerializeField] private float pulsoFase2 = 1.6f;

    [Header("Movimiento")]
    [SerializeField] private float velocidadCaminar = 2f;
    [SerializeField] private float distanciaCaminar = 6f;
    [SerializeField] private float tiempoMaxCaminar = 2.5f;
    [SerializeField] private float pausaEntreAtaques = 1f;
    [SerializeField] private float sueloY = 0f;
    [SerializeField] private bool mirarIzquierdaAlInicio = true;

    [Header("Bola y cadena")]
    [SerializeField] private Transform bola;
    [SerializeField] private SpriteRenderer cadena;
    [Tooltip("Mano que sostiene la cadena, relativa al jefe mirando a la derecha")]
    [SerializeField] private Vector2 mano = new Vector2(2.04f, 3.14f);
    [Tooltip("Posición de la bola en reposo, relativa al jefe mirando a la derecha")]
    [SerializeField] private Vector2 bolaReposo = new Vector2(2.13f, 1.25f);
    [SerializeField] private float radioBola = 0.62f;

    [Header("Ataque 1: Bolazo")]
    [SerializeField] private float avisoBolazo = 0.7f;
    [SerializeField] private float vueloBolazo = 0.55f;
    [SerializeField] private float alcanceBolazo = 9f;
    [SerializeField] private float danioBola = 25f;
    [SerializeField] private float radioImpacto = 1.6f;
    [SerializeField] private float danioImpacto = 15f;
    [SerializeField] private Vector2 empujeBola = new Vector2(8f, 7f);
    [SerializeField] private float duracionAtascado = 1.2f;
    [SerializeField] private float recogerBola = 0.5f;
    [SerializeField] private float cooldownBolazo = 3.5f;
    [SerializeField] private ParticleSystem polvoImpacto;

    [Header("Ataque 2: Barrido")]
    [SerializeField] private float avisoBarrido = 0.6f;
    [SerializeField] private float radioBarrido = 3.3f;
    [SerializeField] private float vueltasBarrido = 1.5f;
    [SerializeField] private float vueltasBarridoFase2 = 2.5f;
    [SerializeField] private float duracionVuelta = 0.9f;
    [SerializeField] private float cooldownBarrido = 5f;
    [Tooltip("El barrido se usa si el jugador está a esta distancia o menos")]
    [SerializeField] private float distanciaBarrido = 5f;

    [Header("Ataque 3: Pisotón")]
    [SerializeField] private GameObject prefabOnda;
    [SerializeField] private float avisoPisoton = 0.65f;
    [SerializeField] private float impulsoSalto = 11f;
    [SerializeField] private float separacionOnda = 1.6f;
    [SerializeField] private float cooldownPisoton = 5.5f;

    [Header("Referencias")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private JefeAnimador animador;   // animaciones de sprites (opcional)
    [SerializeField] private Collider2D colliderCuerpo;
    [SerializeField] private ParticleSystem blindajeRoto;
    [SerializeField] private ParticleSystem humoBlindaje;
    [SerializeField] private GameObject prefabExplosion;

    [Header("Sonidos (opcionales)")]
    [SerializeField] private AudioClip sonidoLanzar;
    [SerializeField] private AudioClip sonidoImpacto;
    [SerializeField] private AudioClip sonidoPisoton;
    [SerializeField] private AudioClip sonidoAlarma;
    [SerializeField] private AudioClip sonidoMuerte;

    public override string Nombre => nombre;
    public override float Vida => vida;
    public override float VidaMaxima => vidaMaxima;
    public override bool EnFase2 => fase2;
    public Estado EstadoActual => estado;

    private static readonly int IdFlash = Shader.PropertyToID("_FlashAmount");
    private static readonly int IdTinte = Shader.PropertyToID("_Tint");

    private Rigidbody2D rb;
    private MaterialPropertyBlock mpb;
    private Transform jugador;
    private Transform visual;
    private Vector3 visualBase;
    private SpriteRenderer spriteBola;
    private Estado estado = Estado.Inactivo;
    private float vida;
    private bool fase2, blindajeRotoActivo;
    private bool mirandoIzquierda;
    private float flash, aviso, temblor, agachado, paso;
    private bool bolaLibre;            // la bola la mueve un ataque (no cuelga de la mano)
    private float limiteIzq = float.NegativeInfinity, limiteDer = float.PositiveInfinity;
    private Vector3 posicionInicial;
    private TipoAtaque ultimoAtaque = TipoAtaque.Ninguno;
    private int repeticiones;
    private readonly Dictionary<TipoAtaque, float> listoEn = new Dictionary<TipoAtaque, float>();
    private Coroutine rutina;
    private float proximoGolpeBola;

    private float Dir => mirandoIzquierda ? -1f : 1f;
    private float MultVelocidad => fase2 ? multiplicadorVelocidadFase2 : 1f;
    private float MultCooldown => fase2 ? multiplicadorCooldownFase2 : 1f;
    private Vector2 Punto(Vector2 local) => (Vector2)transform.position + new Vector2(local.x * Dir, local.y);
    private Vector2 Mano => Punto(mano) + Vector2.down * agachado;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.bodyType = RigidbodyType2D.Kinematic;
        if (colliderCuerpo == null) colliderCuerpo = GetComponent<Collider2D>();
        if (animador == null) animador = GetComponentInChildren<JefeAnimador>();
        visual = spriteRenderer != null ? spriteRenderer.transform : transform;
        visualBase = visual.localPosition;
        if (bola != null) spriteBola = bola.GetComponent<SpriteRenderer>();
        mpb = new MaterialPropertyBlock();
        posicionInicial = transform.position;
        ReiniciarValores();
        Mirar(mirarIzquierdaAlInicio);
        ColocarBolaEnReposo();
        ActualizarCadena();
        Anim("Idle");
    }

    private bool Animado => animador != null && animador.TieneAnimaciones;

    // Cambia la animación del sprite; si no existe prueba las siguientes (o se queda con la que tenía)
    private void Anim(float duracion, params string[] nombres)
    {
        if (animador != null) animador.ReproducirPrimera(duracion, nombres);
    }
    private void Anim(string nombre) => Anim(0f, nombre);

    private void Start()
    {
        if (colliderCuerpo == null) return;
        foreach (PlatformEffector2D pe in FindObjectsByType<PlatformEffector2D>())
            foreach (Collider2D c in pe.GetComponents<Collider2D>())
                Physics2D.IgnoreCollision(colliderCuerpo, c, true);
    }

    private void ReiniciarValores()
    {
        vida = vidaMaxima;
        fase2 = blindajeRotoActivo = false;
        ultimoAtaque = TipoAtaque.Ninguno;
        repeticiones = 0;
        listoEn.Clear();
        flash = aviso = temblor = agachado = 0f;
        bolaLibre = false;
        if (humoBlindaje != null) humoBlindaje.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    // ---------------------------------------------------------------- API de la arena

    public override void ConfigurarArena(float izquierda, float derecha)
    {
        limiteIzq = izquierda;
        limiteDer = derecha;
    }

    public override void Activar(Transform objetivo)
    {
        if (estado != Estado.Inactivo) return;
        jugador = objetivo;
        var colJugador = objetivo != null ? objetivo.GetComponent<Collider2D>() : null;
        if (colJugador != null && colliderCuerpo != null) Physics2D.IgnoreCollision(colliderCuerpo, colJugador, true);
        rb.bodyType = RigidbodyType2D.Dynamic;
        listoEn[TipoAtaque.Bolazo] = Time.time + 1f;
        listoEn[TipoAtaque.Pisoton] = Time.time + 3f;
        listoEn[TipoAtaque.Barrido] = Time.time + 2f;
        AvisarVida(vida, vidaMaxima);
        CambiarRutina(RutinaIdle(0.8f));
    }

    public override void Reiniciar()
    {
        CambiarRutina(null);
        OndaChoque.DestruirTodas();
        estado = Estado.Inactivo;
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.position = posicionInicial;
        transform.position = posicionInicial;
        if (colliderCuerpo != null) colliderCuerpo.enabled = true;
        visual.localRotation = Quaternion.identity;
        visual.localPosition = visualBase;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        if (spriteBola != null) spriteBola.color = Color.white;
        ReiniciarValores();
        Mirar(mirarIzquierdaAlInicio);
        ColocarBolaEnReposo();
        Anim("Idle");
        AvisarVida(vida, vidaMaxima);
    }

    // ---------------------------------------------------------------- Daño

    public override void TakeDamage(float amount) => RecibirDanio(amount);
    public override void RecibirDanioExplosion(float amount) => RecibirDanio(amount * multiplicadorExplosiones);

    private void RecibirDanio(float amount)
    {
        if (estado == Estado.Inactivo || estado == Estado.Muerte) return;
        float mult = estado == Estado.Atascado ? multiplicadorAtascado : 1f;
        if (blindajeRotoActivo) mult *= multiplicadorBlindajeRoto;
        vida = Mathf.Max(0f, vida - amount * mult);
        flash = 1f;
        AvisarVida(vida, vidaMaxima);

        if (vida <= 0f) { Morir(); return; }
        if (!blindajeRotoActivo && vida <= vidaMaxima * umbralBlindajeRoto)
        {
            blindajeRotoActivo = true;
            if (blindajeRoto != null) blindajeRoto.Play(true);
            if (humoBlindaje != null) humoBlindaje.Play(true);
            CameraFollow.Shake(0.2f, 0.25f);
        }
        // En el aire (pisotón) no se interrumpe: la fase 2 empieza al caer
        if (!fase2 && vida <= vidaMaxima * umbralFase2 && estado != Estado.Ataque)
        {
            fase2 = true;
            CambiarRutina(RutinaAlarma());
        }
    }

    private void Morir()
    {
        CambiarRutina(null);
        estado = Estado.Muerte;
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        if (colliderCuerpo != null) colliderCuerpo.enabled = false;
        OndaChoque.DestruirTodas();
        SoundFX.Play(sonidoMuerte);
        AvisarDerrota();
        StartCoroutine(RutinaMuerte());
    }

    private IEnumerator RutinaMuerte()
    {
        // La bola cae al piso
        bolaLibre = true;
        Anim(0.35f + 5 * 0.22f + 0.6f, "Muerte");
        if (bola != null)
        {
            Vector2 desde = bola.position;
            Vector2 hasta = new Vector2(desde.x, sueloY + radioBola);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                bola.position = Vector2.Lerp(desde, hasta, (t / 0.35f) * (t / 0.35f));
                ActualizarCadena();
                yield return null;
            }
            bola.position = hasta;
            ActualizarCadena();
        }
        for (int i = 0; i < 5; i++)
        {
            Explosion(transform.position + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(1f, 5f), 0f), 0.7f);
            CameraFollow.Shake(0.25f, 0.25f);
            temblor = 1f;
            yield return new WaitForSeconds(0.22f);
        }
        Explosion(transform.position + Vector3.up * 3.2f, 1.6f);   // el núcleo del pecho
        CameraFollow.Shake(0.5f, 0.6f);
        // Cae de rodillas: se inclina y se hunde un poco (la animación de muerte ya lo hace)
        float giro = mirandoIzquierda ? -1f : 1f;
        Vector3 desdeV = visual.localPosition;
        float duracionCaida = Animado && animador.Tiene("Muerte") ? 0f : 0.6f;
        for (float t = 0f; t < duracionCaida; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.6f);
            visual.localRotation = Quaternion.Euler(0f, 0f, 12f * giro * k);
            visual.localPosition = desdeV + Vector3.down * 0.35f * k;
            yield return null;
        }
        Color chatarra = new Color(0.35f, 0.32f, 0.3f);
        if (spriteRenderer != null) spriteRenderer.color = chatarra;
        if (spriteBola != null) spriteBola.color = chatarra;
        if (humoBlindaje != null) humoBlindaje.Play(true);
    }

    private void Explosion(Vector3 pos, float escala)
    {
        if (prefabExplosion == null) return;
        var e = Instantiate(prefabExplosion, pos, Quaternion.identity);
        e.transform.localScale = Vector3.one * escala;
    }

    // ---------------------------------------------------------------- Ciclo

    private void FixedUpdate()
    {
        if (estado == Estado.Inactivo || estado == Estado.Muerte || float.IsInfinity(limiteIzq)) return;
        float mitad = colliderCuerpo != null ? colliderCuerpo.bounds.extents.x : 1.4f;
        float x = Mathf.Clamp(rb.position.x, limiteIzq + mitad, limiteDer - mitad);
        if (!Mathf.Approximately(x, rb.position.x)) rb.position = new Vector2(x, rb.position.y);
    }

    private void Update()
    {
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 10f);
        temblor = Mathf.MoveTowards(temblor, 0f, Time.deltaTime * 2f);
        AplicarVisual();
    }

    private void LateUpdate()
    {
        if (!bolaLibre && estado != Estado.Muerte) ColocarBolaEnReposo();
        ActualizarCadena();
    }

    private void AplicarVisual()
    {
        if (spriteRenderer == null) return;
        if (estado != Estado.Muerte)
        {
            float vx = Mathf.Abs(rb.linearVelocity.x);
            if (vx > 0.1f && estado == Estado.Caminar) paso += Time.deltaTime * vx * 2f;
            else paso = Mathf.MoveTowards(paso, Mathf.Round(paso / Mathf.PI) * Mathf.PI, Time.deltaTime * 4f);
            float rebote = Mathf.Abs(Mathf.Sin(paso)) * 0.14f;
            float ladeo = Mathf.Sin(paso) * 2f;
            float bajada = agachado;
            // Las animaciones ya traen el paso y el agacharse
            if (Animado) { rebote = 0f; ladeo = 0f; bajada = 0f; }
            Vector3 sacudida = temblor > 0f ? (Vector3)(Random.insideUnitCircle * 0.07f * temblor) : Vector3.zero;
            visual.localPosition = visualBase + new Vector3(0f, rebote - bajada, 0f) + sacudida;
            visual.localRotation = Quaternion.Euler(0f, 0f, ladeo);
        }

        spriteRenderer.GetPropertyBlock(mpb);
        mpb.SetFloat(IdFlash, Mathf.Max(flash, aviso * (0.35f + 0.35f * Mathf.Sin(Time.time * 30f))));
        Color tinte = Color.white;
        if (fase2 && estado != Estado.Muerte)
        {
            float k = Mathf.Sin(Time.time * pulsoFase2 * Mathf.PI * 2f) * 0.5f + 0.5f;
            tinte = Color.Lerp(Color.Lerp(Color.white, tinteFase2, 0.45f), tinteFase2, k);
        }
        mpb.SetColor(IdTinte, tinte);
        spriteRenderer.SetPropertyBlock(mpb);
    }

    // La bola cuelga de la mano con un leve balanceo
    private void ColocarBolaEnReposo()
    {
        if (bola == null) return;
        float balanceo = Mathf.Sin(Time.time * 2.2f) * 0.08f - Mathf.Clamp(rb != null ? rb.linearVelocity.x : 0f, -3f, 3f) * 0.05f;
        bola.position = Punto(bolaReposo) + new Vector2(balanceo, -agachado);
    }

    // La cadena va de la mano a la bola: sprite en modo Tiled, girado y estirado
    private void ActualizarCadena()
    {
        if (cadena == null || bola == null) return;
        Vector2 a = Mano;
        Vector2 b = (Vector2)bola.position + ((Vector2)Mano - (Vector2)bola.position).normalized * radioBola * 0.8f;
        Vector2 d = b - a;
        cadena.transform.position = a;
        cadena.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
        float escala = Mathf.Max(0.0001f, cadena.transform.lossyScale.y);
        cadena.size = new Vector2(cadena.size.x, Mathf.Max(0.05f, d.magnitude / escala));
    }

    private void CambiarRutina(IEnumerator nueva)
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
        if (rb.bodyType == RigidbodyType2D.Dynamic) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        aviso = 0f;
        agachado = 0f;
        bolaLibre = false;
        if (nueva != null) rutina = StartCoroutine(nueva);
    }

    // ---------------------------------------------------------------- Elegir qué hacer

    private IEnumerator RutinaIdle(float pausa)
    {
        // Si bajó del umbral durante un ataque, la fase 2 empieza al terminarlo
        if (!fase2 && vida <= vidaMaxima * umbralFase2)
        {
            fase2 = true;
            rutina = StartCoroutine(RutinaAlarma());
            yield break;
        }
        estado = Estado.Idle;
        Anim("Idle");
        float fin = Time.time + pausa;
        while (Time.time < fin) { MirarJugador(); yield return null; }

        TipoAtaque ataque = ElegirAtaque();
        if (ataque == TipoAtaque.Ninguno) { rutina = StartCoroutine(RutinaCaminar()); yield break; }
        repeticiones = ataque == ultimoAtaque ? repeticiones + 1 : 1;
        ultimoAtaque = ataque;
        switch (ataque)
        {
            case TipoAtaque.Bolazo: rutina = StartCoroutine(RutinaBolazo()); break;
            case TipoAtaque.Barrido: rutina = StartCoroutine(RutinaBarrido()); break;
            case TipoAtaque.Pisoton: rutina = StartCoroutine(RutinaPisoton()); break;
        }
    }

    private IEnumerator RutinaCaminar()
    {
        estado = Estado.Caminar;
        Anim("Caminar");
        float fin = Time.time + tiempoMaxCaminar;
        while (Time.time < fin && jugador != null)
        {
            MirarJugador();
            float dx = jugador.position.x - transform.position.x;
            if (Mathf.Abs(dx) <= distanciaCaminar) break;
            float vx = Mathf.Sign(dx) * velocidadCaminar * MultVelocidad;
            if ((vx < 0f && transform.position.x <= limiteIzq + 2.5f) || (vx > 0f && transform.position.x >= limiteDer - 2.5f)) break;
            rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
            yield return null;
        }
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        rutina = StartCoroutine(RutinaIdle(0.25f));
    }

    // Cerca: barrido; a media/larga distancia: bolazo; el pisotón sirve a cualquier distancia.
    private TipoAtaque ElegirAtaque()
    {
        float distancia = jugador != null ? Mathf.Abs(jugador.position.x - transform.position.x) : 0f;
        var opciones = new List<(TipoAtaque t, float peso)>();
        void Agregar(TipoAtaque t, float peso)
        {
            if (peso <= 0f || Time.time < (listoEn.TryGetValue(t, out float v) ? v : 0f)) return;
            if (t == ultimoAtaque && repeticiones >= 2) return;
            opciones.Add((t, peso));
        }
        Agregar(TipoAtaque.Barrido, distancia <= distanciaBarrido ? 3.5f : 0f);
        Agregar(TipoAtaque.Bolazo, distancia > 3f && distancia <= alcanceBolazo + 1f ? 3f : 0f);
        Agregar(TipoAtaque.Pisoton, 2.5f);
        if (opciones.Count == 0) return TipoAtaque.Ninguno;

        if (!fase2)
        {
            opciones.Sort((a, b) => b.peso.CompareTo(a.peso));
            foreach (var o in opciones) if (o.t != ultimoAtaque) return o.t;
            return opciones[0].t;
        }
        float total = 0f; foreach (var o in opciones) total += o.peso;
        float r = Random.value * total;
        foreach (var o in opciones) { r -= o.peso; if (r <= 0f) return o.t; }
        return opciones[opciones.Count - 1].t;
    }

    private void PonerCooldown(TipoAtaque t, float s) => listoEn[t] = Time.time + s * MultCooldown;

    // ---------------------------------------------------------------- Bolazo

    private IEnumerator RutinaBolazo()
    {
        estado = Estado.Ataque;
        int veces = fase2 ? 2 : 1;
        for (int v = 0; v < veces; v++)
        {
            MirarJugador();
            bolaLibre = true;
            // Aviso: la bola sube hacia atrás, por encima del hombro
            Vector2 desde = bola.position;
            float dur = avisoBolazo / Mathf.Lerp(1f, MultVelocidad, 0.5f);
            Anim(dur, "AvisoBolazo");
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                bola.position = Vector2.Lerp(desde, Punto(new Vector2(-0.8f, 6f)), k);
                aviso = k;
                temblor = 0.3f;
                yield return null;
            }
            aviso = 0f;

            // Lanzamiento en arco hacia donde está el jugador
            SoundFX.Play(sonidoLanzar);
            Anim(vueloBolazo / MultVelocidad * 1.6f, "LanzarBolazo");
            Vector2 origen = bola.position;
            float objetivoX = jugador != null ? jugador.position.x : transform.position.x + Dir * 6f;
            float dx = Mathf.Clamp(objetivoX - Mano.x, -alcanceBolazo, alcanceBolazo);
            if (!float.IsInfinity(limiteIzq)) dx = Mathf.Clamp(Mano.x + dx, limiteIzq + 1f, limiteDer - 1f) - Mano.x;
            Vector2 destino = new Vector2(Mano.x + dx, sueloY + radioBola);
            float vuelo = vueloBolazo / MultVelocidad;
            for (float t = 0f; t < vuelo; t += Time.deltaTime)
            {
                float k = t / vuelo;
                Vector2 p = Vector2.Lerp(origen, destino, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
                bola.position = p;
                GolpearConBola(danioBola);
                yield return null;
            }
            bola.position = destino;

            // Impacto
            SoundFX.Play(sonidoImpacto);
            CameraFollow.Shake(0.35f, 0.35f);
            if (polvoImpacto != null) { polvoImpacto.transform.position = destino + Vector2.down * radioBola; polvoImpacto.Play(true); }
            DanarArea(destino, radioImpacto, danioImpacto);

            // Atascada: el jefe queda expuesto mientras tira de la cadena
            estado = Estado.Atascado;
            // Sin hoja de JalarCadena se queda con el brazo estirado del lanzamiento
            Anim("JalarCadena");
            float fin = Time.time + duracionAtascado * (v == veces - 1 ? 1f : 0.4f);
            while (Time.time < fin) { temblor = 0.3f; yield return null; }
            estado = Estado.Ataque;

            // La recoge
            Vector2 suelo = bola.position;
            for (float t = 0f; t < recogerBola; t += Time.deltaTime)
            {
                bola.position = Vector2.Lerp(suelo, Punto(bolaReposo), Mathf.SmoothStep(0f, 1f, t / recogerBola));
                yield return null;
            }
            bolaLibre = false;
        }
        PonerCooldown(TipoAtaque.Bolazo, cooldownBolazo);
        rutina = StartCoroutine(RutinaIdle(pausaEntreAtaques * MultCooldown));
    }

    // ---------------------------------------------------------------- Barrido

    private IEnumerator RutinaBarrido()
    {
        estado = Estado.Ataque;
        MirarJugador();
        bolaLibre = true;
        // Aviso: arrastra la bola hacia atrás
        Vector2 desde = bola.position;
        float angulo0 = mirandoIzquierda ? 0f : 180f;   // empieza detrás del jefe
        float dur = avisoBarrido / Mathf.Lerp(1f, MultVelocidad, 0.5f);
        Anim("Barrido");
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / dur);
            bola.position = Vector2.Lerp(desde, Orbita(angulo0), k);
            aviso = k;
            yield return null;
        }
        aviso = 0f;

        // Gira por arriba hacia adelante (sentido según hacia dónde mira)
        SoundFX.Play(sonidoLanzar);
        float vueltas = fase2 ? vueltasBarridoFase2 : vueltasBarrido;
        float total = duracionVuelta * vueltas / MultVelocidad;
        float sentido = mirandoIzquierda ? 1f : -1f;
        for (float t = 0f; t < total; t += Time.deltaTime)
        {
            bola.position = Orbita(angulo0 + sentido * 360f * vueltas * (t / total));
            GolpearConBola(danioBola * 0.8f);
            yield return null;
        }

        Vector2 final = bola.position;
        Anim("Idle");
        for (float t = 0f; t < recogerBola; t += Time.deltaTime)
        {
            bola.position = Vector2.Lerp(final, Punto(bolaReposo), Mathf.SmoothStep(0f, 1f, t / recogerBola));
            yield return null;
        }
        bolaLibre = false;
        PonerCooldown(TipoAtaque.Barrido, cooldownBarrido);
        rutina = StartCoroutine(RutinaIdle(pausaEntreAtaques * MultCooldown));
    }

    private Vector2 Orbita(float grados)
    {
        float r = grados * Mathf.Deg2Rad;
        Vector2 c = Mano;
        Vector2 p = c + new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * radioBarrido;
        p.y = Mathf.Max(p.y, sueloY + radioBola);   // no se mete en el piso
        return p;
    }

    // ---------------------------------------------------------------- Pisotón

    private IEnumerator RutinaPisoton()
    {
        estado = Estado.Ataque;
        int veces = fase2 ? 2 : 1;
        for (int v = 0; v < veces; v++)
        {
            MirarJugador();
            // Aviso: se agacha
            float dur = avisoPisoton / Mathf.Lerp(1f, MultVelocidad, 0.5f) * (v == 0 ? 1f : 0.6f);
            Anim(dur, "AvisoPisoton");
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                agachado = Mathf.SmoothStep(0f, 0.35f, t / dur);
                aviso = t / dur * 0.7f;
                temblor = 0.4f;
                yield return null;
            }
            aviso = 0f;
            agachado = 0f;

            // Salta y cae
            float y0 = rb.position.y;
            // Lo que tarda en subir y bajar con su gravedad
            float g = Mathf.Abs(Physics2D.gravity.y * rb.gravityScale);
            Anim(g > 0f ? 2f * impulsoSalto / g : 0f, "SaltoPisoton");
            rb.linearVelocity = new Vector2(0f, impulsoSalto);
            yield return new WaitForFixedUpdate();
            float limite = Time.time + 3f;
            while (Time.time < limite && !(rb.linearVelocity.y <= 0.01f && rb.position.y <= y0 + 0.05f)) yield return new WaitForFixedUpdate();

            SoundFX.Play(sonidoPisoton);
            Anim(0.45f, "CaidaPisoton");
            CameraFollow.Shake(0.4f, 0.45f);
            if (polvoImpacto != null) { polvoImpacto.transform.position = transform.position; polvoImpacto.Play(true); }
            SoltarOnda(-1f);
            SoltarOnda(1f);
            yield return new WaitForSeconds(0.45f);
        }
        PonerCooldown(TipoAtaque.Pisoton, cooldownPisoton);
        rutina = StartCoroutine(RutinaIdle(pausaEntreAtaques * MultCooldown));
    }

    private void SoltarOnda(float dir)
    {
        if (prefabOnda == null) return;
        Vector3 p = new Vector3(transform.position.x + dir * separacionOnda, sueloY, 0f);
        var o = Instantiate(prefabOnda, p, Quaternion.identity).GetComponent<OndaChoque>();
        if (o != null) o.Lanzar(dir, limiteIzq, limiteDer, MultVelocidad);
    }

    // ---------------------------------------------------------------- Fase 2

    private IEnumerator RutinaAlarma()
    {
        estado = Estado.Alarma;
        SoundFX.Play(sonidoAlarma);
        CameraFollow.Shake(0.3f, 0.6f);
        Anim(1.6f, "Alarma");
        float t = 0f;
        while (t < 1.6f) { t += Time.deltaTime; aviso = 0.5f + 0.5f * Mathf.Sin(t * 14f); temblor = 0.6f; yield return null; }
        aviso = 0f;
        listoEn[TipoAtaque.Pisoton] = Time.time;   // abre la fase 2 con un pisotón doble
        rutina = StartCoroutine(RutinaIdle(0.3f));
    }

    // ---------------------------------------------------------------- Golpes

    private void GolpearConBola(float danio)
    {
        if (bola == null || Time.time < proximoGolpeBola) return;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(bola.position, radioBola, Physics2D.AllLayers))
        {
            if (hit.CompareTag("Player"))
            {
                var hp = hit.GetComponent<PlayerHealth>();
                if (hp == null || hp.EstaMuerto) continue;
                hp.TakeDamage(danio);
                float lado = hit.transform.position.x >= bola.position.x ? 1f : -1f;
                if (hit.attachedRigidbody != null) hit.attachedRigidbody.linearVelocity = new Vector2(lado * empujeBola.x, empujeBola.y);
                CameraFollow.Shake(0.25f, 0.25f);
                proximoGolpeBola = Time.time + 0.8f;
                return;
            }
            var barril = hit.GetComponent<BarrilExplosivo>();
            if (barril != null) barril.Explotar();
        }
    }

    private void DanarArea(Vector2 centro, float radio, float danio)
    {
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(centro, radio, Physics2D.AllLayers))
        {
            var barril = hit.GetComponent<BarrilExplosivo>();
            if (barril != null) { barril.Explotar(); continue; }
            if (!hit.CompareTag("Player") || Time.time < proximoGolpeBola) continue;
            var hp = hit.GetComponent<PlayerHealth>();
            if (hp == null || hp.EstaMuerto) continue;
            hp.TakeDamage(danio);
            proximoGolpeBola = Time.time + 0.8f;
        }
    }

    // ---------------------------------------------------------------- Utilidades

    private void MirarJugador()
    {
        if (jugador == null) return;
        float dx = jugador.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.3f) Mirar(dx < 0f);
    }

    // La imagen mira a la derecha (la bola cuelga de la mano derecha): flipX cuando mira a la izquierda
    private void Mirar(bool izquierda)
    {
        mirandoIzquierda = izquierda;
        if (spriteRenderer != null) spriteRenderer.flipX = izquierda;
    }

    private void OnDrawGizmosSelected()
    {
        float d = mirandoIzquierda ? -1f : 1f;
        Vector2 m = (Vector2)transform.position + new Vector2(mano.x * d, mano.y);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(m, 0.15f);
        Gizmos.DrawWireSphere(m, radioBarrido);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere((Vector2)transform.position + new Vector2(bolaReposo.x * d, bolaReposo.y), radioBola);
    }
}
