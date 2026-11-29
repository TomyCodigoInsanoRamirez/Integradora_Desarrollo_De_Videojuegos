using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Jefe del Nivel 3: "Robot Lanzallamas" (versión provisional sobre una imagen fija; las
// animaciones se simulan por código: paso con balanceo, retroceso, temblores, parpadeos).
// Estados: Inactivo → Idle/Caminar → Ataque (Llamarada / Bolas de fuego / Embestida) →
//          Recalentado o Aturdido → Muerte.
//   - Llamarada: aviso (tiembla, la boquilla brilla) y lanza fuego al frente unos segundos.
//     Al terminar queda RECALENTADO un momento (echa humo, recibe más daño).
//   - Bolas de fuego: el tanque de la espalda lanza bolas en arco alrededor del jugador; al caer
//     dejan charcos de fuego en el piso.
//   - Embestida: aviso y carrera en línea recta; si choca con la compuerta queda ATURDIDO
//     (doble de daño) y la compuerta se abolla.
// Fase 2 (50%): alarma, tinte rojo, +30% velocidad, -30% cooldowns, más bolas y charcos más largos.
// Al 20%: blindaje roto (+25% daño).
[RequireComponent(typeof(Rigidbody2D))]
public class JefeRobotLanzallamas : JefeBase
{
    public enum Estado { Inactivo, Idle, Caminar, Ataque, Recalentado, Aturdido, Alarma, Muerte }
    private enum TipoAtaque { Ninguno, Llamarada, Bolas, Embestida }

    [Header("Nombre (barra de vida)")]
    [SerializeField] private string nombre = "Robot Lanzallamas";

    [Header("Vida")]
    [Tooltip("Una bala del jugador hace 10. 260 = 26 balas")]
    [SerializeField] private float vidaMaxima = 260f;
    [SerializeField] private float multiplicadorRecalentado = 1.5f;
    [SerializeField] private float multiplicadorAturdido = 2f;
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
    [SerializeField] private float velocidadCaminar = 2.2f;
    [Tooltip("Hasta qué distancia del jugador camina antes de atacar")]
    [SerializeField] private float distanciaCaminar = 5f;
    [SerializeField] private float tiempoMaxCaminar = 2.5f;
    [SerializeField] private float pausaEntreAtaques = 1f;
    [SerializeField] private float sueloY = 0f;
    [SerializeField] private bool mirarIzquierdaAlInicio = true;

    [Header("Ataque 1: Llamarada")]
    [Tooltip("Boquilla del arma, relativa al jefe mirando a la derecha")]
    [SerializeField] private Vector2 boquilla = new Vector2(2.2f, 2.45f);
    [Tooltip("Largo del fuego que ya viene dibujado en la animación: el chorro del juego empieza donde termina")]
    [SerializeField] private float largoLlamaDibujada = 0f;
    [SerializeField] private float alcanceLlamarada = 6.5f;
    [SerializeField] private float altoLlamarada = 2.2f;
    [Tooltip("La llamarada solo se usa si el jugador está a esta distancia o menos")]
    [SerializeField] private float distanciaLlamarada = 7.5f;
    [SerializeField] private float avisoLlamarada = 0.75f;
    [SerializeField] private float duracionLlamarada = 1.6f;
    [SerializeField] private float duracionLlamaradaFase2 = 2.2f;
    [SerializeField] private float danioLlamarada = 9f;
    [SerializeField] private float intervaloDanioLlamarada = 0.3f;
    [SerializeField] private float duracionRecalentado = 1.4f;
    [SerializeField] private float cooldownLlamarada = 3.5f;
    [SerializeField] private ParticleSystem llama;
    [SerializeField] private ParticleSystem piloto;

    [Header("Ataque 2: Bolas de fuego")]
    [SerializeField] private GameObject prefabBolaFuego;
    [Tooltip("Salida de las bolas (tanque de la espalda), relativa al jefe mirando a la derecha")]
    [SerializeField] private Vector2 salidaBolas = new Vector2(-1.5f, 4.4f);
    [SerializeField] private int bolasFase1 = 3;
    [SerializeField] private int bolasFase2 = 5;
    [SerializeField] private float separacionBolas = 2.4f;
    [SerializeField] private float tiempoVueloBola = 1.15f;
    [SerializeField] private float intervaloBolas = 0.28f;
    [SerializeField] private float avisoBolas = 0.55f;
    [SerializeField] private float duracionCharco = 3f;
    [SerializeField] private float duracionCharcoFase2 = 4.5f;
    [SerializeField] private float cooldownBolas = 5f;

    [Header("Ataque 3: Embestida")]
    [SerializeField] private float avisoEmbestida = 0.8f;
    [SerializeField] private float velocidadEmbestida = 11f;
    [SerializeField] private float pasadoDelJugador = 4f;
    [SerializeField] private float danioEmbestida = 25f;
    [SerializeField] private Vector2 empujeEmbestida = new Vector2(9f, 6f);
    [SerializeField] private Vector2 golpeCentro = new Vector2(1.2f, 2f);
    [SerializeField] private Vector2 golpeTamano = new Vector2(2f, 3.6f);
    [SerializeField] private float recuperacionEmbestida = 0.6f;
    [SerializeField] private float duracionAturdido = 2.4f;
    [SerializeField] private float cooldownEmbestida = 5f;

    [Header("Referencias")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private JefeAnimador animador;   // animaciones de sprites (opcional)
    [SerializeField] private Collider2D colliderCuerpo;
    [SerializeField] private ParticleSystem humoRecalentado;
    [SerializeField] private ParticleSystem chispasAturdido;
    [SerializeField] private ParticleSystem blindajeRoto;
    [SerializeField] private ParticleSystem humoBlindaje;
    [SerializeField] private GameObject prefabExplosion;

    [Header("Sonidos (opcionales)")]
    [SerializeField] private AudioClip sonidoLlamarada;
    [SerializeField] private AudioClip sonidoLanzarBola;
    [SerializeField] private AudioClip sonidoAvisoEmbestida;
    [SerializeField] private AudioClip sonidoEmbestida;
    [SerializeField] private AudioClip sonidoChoque;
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
    private Estado estado = Estado.Inactivo;
    private float vida;
    private bool fase2, blindajeRotoActivo;
    private bool mirandoIzquierda;
    private float flash, aviso, temblor;
    private float paso;               // fase del balanceo al caminar
    private float retroceso;          // 0..1 sacudida del arma al disparar
    private float limiteIzq = float.NegativeInfinity, limiteDer = float.PositiveInfinity;
    private Vector3 posicionInicial;
    private TipoAtaque ultimoAtaque = TipoAtaque.Ninguno;
    private int repeticiones;
    private readonly Dictionary<TipoAtaque, float> listoEn = new Dictionary<TipoAtaque, float>();
    private Coroutine rutina;

    private float Dir => mirandoIzquierda ? -1f : 1f;
    private float MultVelocidad => fase2 ? multiplicadorVelocidadFase2 : 1f;
    private float MultCooldown => fase2 ? multiplicadorCooldownFase2 : 1f;
    private Vector2 PuntoLocal(Vector2 p) => (Vector2)transform.position + new Vector2(p.x * Dir, p.y);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.bodyType = RigidbodyType2D.Kinematic;   // mientras espera no lo empuja nada
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animador == null) animador = GetComponentInChildren<JefeAnimador>();
        if (colliderCuerpo == null) colliderCuerpo = GetComponent<Collider2D>();
        visual = spriteRenderer != null ? spriteRenderer.transform : transform;
        visualBase = visual.localPosition;
        mpb = new MaterialPropertyBlock();
        posicionInicial = transform.position;
        ReiniciarValores();
        Mirar(mirarIzquierdaAlInicio);
        Anim("Idle");
    }

    private bool Animado => animador != null && animador.TieneAnimaciones;

    // Cambia la animación del sprite; si no existe prueba las siguientes (sustitutas parecidas)
    private void Anim(float duracion, params string[] nombres)
    {
        if (animador != null) animador.ReproducirPrimera(duracion, nombres);
    }
    private void Anim(string nombre) => Anim(0f, nombre);

    private void Start()
    {
        // Las plataformas son para el jugador: el jefe pasa por debajo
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
        flash = aviso = temblor = retroceso = 0f;
        Detener(llama, true); Detener(piloto, true); Detener(humoRecalentado, true);
        Detener(chispasAturdido, true); Detener(humoBlindaje, true);
    }

    private static void Detener(ParticleSystem ps, bool limpiar)
    {
        if (ps == null) return;
        ps.Stop(true, limpiar ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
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
        // El jugador lo atraviesa; el daño por contacto solo lo hace la embestida
        var colJugador = objetivo != null ? objetivo.GetComponent<Collider2D>() : null;
        if (colJugador != null && colliderCuerpo != null) Physics2D.IgnoreCollision(colliderCuerpo, colJugador, true);
        rb.bodyType = RigidbodyType2D.Dynamic;
        listoEn[TipoAtaque.Bolas] = Time.time + 1f;
        listoEn[TipoAtaque.Llamarada] = Time.time + 1.5f;
        listoEn[TipoAtaque.Embestida] = Time.time + 4f;
        AvisarVida(vida, vidaMaxima);
        CambiarRutina(RutinaIdle(0.8f));
    }

    public override void Reiniciar()
    {
        CambiarRutina(null);
        BolaFuego.DestruirTodas();
        CharcoFuego.ApagarTodos(true);
        estado = Estado.Inactivo;
        rb.linearVelocity = Vector2.zero;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.position = posicionInicial;
        transform.position = posicionInicial;
        if (colliderCuerpo != null) colliderCuerpo.enabled = true;
        visual.localRotation = Quaternion.identity;
        visual.localPosition = visualBase;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        ReiniciarValores();
        Mirar(mirarIzquierdaAlInicio);
        Anim("Idle");
        AvisarVida(vida, vidaMaxima);
    }

    // ---------------------------------------------------------------- Daño

    public override void TakeDamage(float amount) => RecibirDanio(amount);
    public override void RecibirDanioExplosion(float amount) => RecibirDanio(amount * multiplicadorExplosiones);

    private void RecibirDanio(float amount)
    {
        if (estado == Estado.Inactivo || estado == Estado.Muerte) return;
        float mult = estado == Estado.Aturdido ? multiplicadorAturdido : estado == Estado.Recalentado ? multiplicadorRecalentado : 1f;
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
        if (!fase2 && vida <= vidaMaxima * umbralFase2)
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
        BolaFuego.DestruirTodas();
        CharcoFuego.ApagarTodos(false);
        SoundFX.Play(sonidoMuerte);
        AvisarDerrota();
        StartCoroutine(RutinaMuerte());
    }

    // Explosiones encadenadas, el tanque revienta y cae de espaldas
    private IEnumerator RutinaMuerte()
    {
        Anim(1.7f, "Muerte");
        for (int i = 0; i < 5; i++)
        {
            Explosion(transform.position + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(1f, 4.5f), 0f), 0.7f);
            CameraFollow.Shake(0.25f, 0.25f);
            temblor = 1f;
            yield return new WaitForSeconds(0.22f);
        }
        Explosion(PuntoLocal(salidaBolas), 1.6f);
        CameraFollow.Shake(0.5f, 0.6f);
        // Se desploma: se inclina hacia atrás y se hunde un poco (sin salirse del piso).
        // La animación de muerte ya lo tira de espaldas: entonces no se inclina por código.
        if (Animado && animador.Tiene("Muerte"))
        {
            Explosion(transform.position + Vector3.up * 0.8f, 1.2f);
            if (spriteRenderer != null) spriteRenderer.color = new Color(0.35f, 0.32f, 0.3f);
            if (humoBlindaje != null) humoBlindaje.Play(true);
            yield break;
        }
        float t = 0f;
        float giro = mirandoIzquierda ? -1f : 1f;
        Vector3 desde = visual.localPosition;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / 0.6f);
            visual.localRotation = Quaternion.Euler(0f, 0f, 16f * giro * k);
            visual.localPosition = desde + Vector3.down * 0.3f * k;
            yield return null;
        }
        Explosion(transform.position + Vector3.up * 0.8f, 1.2f);
        if (spriteRenderer != null) spriteRenderer.color = new Color(0.35f, 0.32f, 0.3f);   // chatarra quemada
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
        // Nunca sale de la arena aunque algo lo empuje
        if (estado == Estado.Inactivo || estado == Estado.Muerte || float.IsInfinity(limiteIzq)) return;
        float mitad = colliderCuerpo != null ? colliderCuerpo.bounds.extents.x : 1.2f;
        float x = Mathf.Clamp(rb.position.x, limiteIzq + mitad, limiteDer - mitad);
        if (!Mathf.Approximately(x, rb.position.x)) rb.position = new Vector2(x, rb.position.y);
    }

    private void Update()
    {
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 10f);
        temblor = Mathf.MoveTowards(temblor, 0f, Time.deltaTime * 2f);
        retroceso = Mathf.MoveTowards(retroceso, 0f, Time.deltaTime * 6f);
        AplicarVisual();
    }

    private void AplicarVisual()
    {
        if (spriteRenderer == null) return;
        if (estado != Estado.Muerte)
        {
            // Paso pesado al caminar: sube y baja y se inclina un poco
            float vx = Mathf.Abs(rb.linearVelocity.x);
            if (vx > 0.1f) paso += Time.deltaTime * vx * 2.2f;
            else paso = Mathf.MoveTowards(paso, Mathf.Round(paso / Mathf.PI) * Mathf.PI, Time.deltaTime * 4f);
            float rebote = Mathf.Abs(Mathf.Sin(paso)) * 0.12f;
            float inclinacion = Mathf.Sin(paso) * 2.5f - Dir * Mathf.Clamp01(vx / velocidadEmbestida) * 6f;
            // Las animaciones de caminar y embestir ya traen el paso y la inclinación
            if (Animado) { rebote = 0f; inclinacion = 0f; }
            Vector3 sacudida = temblor > 0f ? (Vector3)(Random.insideUnitCircle * 0.07f * temblor) : Vector3.zero;
            visual.localPosition = visualBase + new Vector3(-Dir * retroceso * 0.12f, rebote, 0f) + sacudida;
            visual.localRotation = Quaternion.Euler(0f, 0f, inclinacion);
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

    private void CambiarRutina(IEnumerator nueva)
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
        if (rb.bodyType == RigidbodyType2D.Dynamic) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        aviso = 0f;
        Detener(llama, false); Detener(piloto, false); Detener(humoRecalentado, false); Detener(chispasAturdido, false);
        if (nueva != null) rutina = StartCoroutine(nueva);
    }

    // ---------------------------------------------------------------- Elegir qué hacer

    private IEnumerator RutinaIdle(float pausa)
    {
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
            case TipoAtaque.Llamarada: rutina = StartCoroutine(RutinaLlamarada()); break;
            case TipoAtaque.Bolas: rutina = StartCoroutine(RutinaBolas()); break;
            case TipoAtaque.Embestida: rutina = StartCoroutine(RutinaEmbestida()); break;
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

    // De cerca prefiere la llamarada, de lejos las bolas; la embestida a media distancia.
    // Fase 1: el de más peso (predecible). Fase 2: al azar ponderado. Nunca 3 veces seguidas el mismo.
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
        Agregar(TipoAtaque.Llamarada, distancia <= distanciaLlamarada ? 3.5f : 0f);
        Agregar(TipoAtaque.Bolas, distancia > distanciaLlamarada ? 3f : 1.5f);
        Agregar(TipoAtaque.Embestida, distancia > 4f ? 2.5f : 1f);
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

    // ---------------------------------------------------------------- Llamarada

    private IEnumerator RutinaLlamarada()
    {
        estado = Estado.Ataque;
        MirarJugador();
        ColocarBoquilla();
        // Aviso: tiembla y la boquilla se enciende (llama piloto)
        if (piloto != null) piloto.Play(true);
        float t = 0f, dur = avisoLlamarada / Mathf.Lerp(1f, MultVelocidad, 0.5f);
        Anim(dur, "AvisoLlamarada");
        while (t < dur) { t += Time.deltaTime; aviso = Mathf.Clamp01(t / dur); temblor = 0.5f; yield return null; }
        aviso = 0f;
        Detener(piloto, false);

        SoundFX.Play(sonidoLlamarada);
        Anim("Llamarada");
        if (llama != null) llama.Play(true);
        float fin = Time.time + (fase2 ? duracionLlamaradaFase2 : duracionLlamarada);
        while (Time.time < fin)
        {
            retroceso = 0.6f;
            Vector2 b = PuntoLocal(boquilla);
            Vector2 centro = b + new Vector2(Dir * alcanceLlamarada * 0.5f, -altoLlamarada * 0.25f);
            ZonaFuego.Danar(centro, new Vector2(alcanceLlamarada, altoLlamarada), danioLlamarada, intervaloDanioLlamarada);
            ReventarBarriles(centro, new Vector2(alcanceLlamarada, altoLlamarada));
            yield return null;
        }
        Detener(llama, false);
        PonerCooldown(TipoAtaque.Llamarada, cooldownLlamarada);

        // Recalentado: echa humo y queda expuesto un momento
        estado = Estado.Recalentado;
        Anim("Recalentado");
        if (humoRecalentado != null) humoRecalentado.Play(true);
        t = 0f;
        while (t < duracionRecalentado) { t += Time.deltaTime; temblor = 0.25f; yield return null; }
        Detener(humoRecalentado, false);
        rutina = StartCoroutine(RutinaIdle(pausaEntreAtaques * MultCooldown));
    }

    // La llama sale de la boquilla hacia donde mira. Si la animación ya dibuja fuego,
    // el chorro del juego empieza donde termina el dibujado (se suman los dos).
    private void ColocarBoquilla()
    {
        float extra = Animado ? largoLlamaDibujada : 0f;
        foreach (ParticleSystem ps in new[] { llama, piloto })
        {
            if (ps == null) continue;
            ps.transform.position = PuntoLocal(boquilla + (ps == llama ? new Vector2(extra, 0f) : Vector2.zero));
            ps.transform.rotation = Quaternion.Euler(0f, 0f, mirandoIzquierda ? 180f : 0f);
        }
    }

    // ---------------------------------------------------------------- Bolas de fuego

    private IEnumerator RutinaBolas()
    {
        estado = Estado.Ataque;
        MirarJugador();
        float t = 0f, dur = avisoBolas / Mathf.Lerp(1f, MultVelocidad, 0.5f);
        int n = fase2 ? bolasFase2 : bolasFase1;
        Anim(dur + n * intervaloBolas / MultVelocidad, "LanzarBolas");
        while (t < dur) { t += Time.deltaTime; aviso = Mathf.Clamp01(t / dur) * 0.7f; yield return null; }
        aviso = 0f;

        float jx = jugador != null ? jugador.position.x : transform.position.x + Dir * 6f;
        // Una justo donde está el jugador y las demás repartidas a los lados (en orden alternado)
        var destinos = new List<float>();
        for (int i = 0; i < n; i++)
        {
            int k = (i + 1) / 2;
            float x = jx + (i == 0 ? 0f : (i % 2 == 1 ? -1f : 1f) * k * separacionBolas);
            if (!float.IsInfinity(limiteIzq)) x = Mathf.Clamp(x, limiteIzq + 1f, limiteDer - 1f);
            destinos.Add(x);
        }
        float intervalo = intervaloBolas / MultVelocidad;
        foreach (float x in destinos)
        {
            LanzarBola(x);
            retroceso = 1f;
            temblor = 0.4f;
            yield return new WaitForSeconds(intervalo);
        }
        PonerCooldown(TipoAtaque.Bolas, cooldownBolas);
        rutina = StartCoroutine(RutinaIdle(pausaEntreAtaques * MultCooldown));
    }

    private void LanzarBola(float destinoX)
    {
        if (prefabBolaFuego == null) return;
        SoundFX.Play(sonidoLanzarBola);
        Vector2 origen = PuntoLocal(salidaBolas);
        GameObject go = Instantiate(prefabBolaFuego, origen, Quaternion.identity);
        var bola = go.GetComponent<BolaFuego>();
        var brb = go.GetComponent<Rigidbody2D>();
        if (bola == null || brb == null) return;
        // Tiro parabólico: llega a (destinoX, suelo) en 'tiempoVueloBola' segundos
        float g = Physics2D.gravity.y * brb.gravityScale;   // negativo
        float T = tiempoVueloBola;
        float vx = (destinoX - origen.x) / T;
        float vy = (sueloY - origen.y - 0.5f * g * T * T) / T;
        bola.Lanzar(new Vector2(vx, vy), sueloY, fase2 ? duracionCharcoFase2 : duracionCharco);
    }

    // ---------------------------------------------------------------- Embestida

    private IEnumerator RutinaEmbestida()
    {
        estado = Estado.Ataque;
        MirarJugador();
        float dir = Dir;
        SoundFX.Play(sonidoAvisoEmbestida);
        float t = 0f, dur = avisoEmbestida / Mathf.Lerp(1f, MultVelocidad, 0.5f);
        Anim(dur, "AvisoEmbestida");
        while (t < dur) { t += Time.deltaTime; aviso = Mathf.Clamp01(t / dur); temblor = 1f; yield return null; }
        aviso = 0f;

        float objetivoX = jugador != null ? jugador.position.x + dir * pasadoDelJugador : transform.position.x + dir * 8f;
        float mitad = colliderCuerpo != null ? colliderCuerpo.bounds.extents.x : 1.2f;
        float pared = dir > 0f ? limiteDer - mitad : limiteIzq + mitad;
        bool chocara = dir > 0f ? objetivoX >= pared : objetivoX <= pared;
        float finX = chocara ? pared : objetivoX;

        SoundFX.Play(sonidoEmbestida);
        Anim("Embestida");
        bool golpeo = false;
        float velocidad = velocidadEmbestida * MultVelocidad;
        float limiteTiempo = Time.time + 4f;
        while ((finX - transform.position.x) * dir > 0.05f && Time.time < limiteTiempo)
        {
            rb.linearVelocity = new Vector2(dir * velocidad, rb.linearVelocity.y);
            if (!golpeo) golpeo = GolpearConEmbestida(dir);
            yield return new WaitForFixedUpdate();
        }
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        PonerCooldown(TipoAtaque.Embestida, cooldownEmbestida);
        if (colliderCuerpo != null) ReventarBarriles(colliderCuerpo.bounds.center, colliderCuerpo.bounds.size);

        if (chocara)
        {
            AvisarChoque(dir);
            rutina = StartCoroutine(RutinaAturdido());
            yield break;
        }
        Anim("Idle");
        yield return new WaitForSeconds(recuperacionEmbestida);
        rutina = StartCoroutine(RutinaIdle(pausaEntreAtaques * 0.5f * MultCooldown));
    }

    private bool GolpearConEmbestida(float dir)
    {
        Vector2 centro = (Vector2)transform.position + new Vector2(golpeCentro.x * dir, golpeCentro.y);
        bool golpeo = false;
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(centro, golpeTamano, 0f, Physics2D.AllLayers))
        {
            if (hit.CompareTag("Player"))
            {
                var hp = hit.GetComponent<PlayerHealth>();
                if (hp == null || hp.EstaMuerto) continue;
                hp.TakeDamage(danioEmbestida);
                if (hit.attachedRigidbody != null) hit.attachedRigidbody.linearVelocity = new Vector2(dir * empujeEmbestida.x, empujeEmbestida.y);
                CameraFollow.Shake(0.25f, 0.25f);
                golpeo = true;
            }
            else
            {
                var barril = hit.GetComponent<BarrilExplosivo>();
                if (barril != null) barril.Explotar();
            }
        }
        return golpeo;
    }

    private static void ReventarBarriles(Vector2 centro, Vector2 tamano)
    {
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(centro, tamano, 0f, Physics2D.AllLayers))
        {
            var barril = hit.GetComponent<BarrilExplosivo>();
            if (barril != null) barril.Explotar();
        }
    }

    private IEnumerator RutinaAturdido()
    {
        estado = Estado.Aturdido;
        // Mientras no haya hoja de Aturdido, la de Recalentado (encorvado, sin fuerzas) lo sustituye
        Anim(0f, "Aturdido", "Recalentado");
        SoundFX.Play(sonidoChoque);
        CameraFollow.Shake(0.4f, 0.4f);
        if (chispasAturdido != null) chispasAturdido.Play(true);
        float t = 0f;
        while (t < duracionAturdido) { t += Time.deltaTime; temblor = 0.45f; yield return null; }
        Detener(chispasAturdido, false);
        rutina = StartCoroutine(RutinaIdle(pausaEntreAtaques * MultCooldown));
    }

    // ---------------------------------------------------------------- Fase 2

    private IEnumerator RutinaAlarma()
    {
        estado = Estado.Alarma;
        SoundFX.Play(sonidoAlarma);
        CameraFollow.Shake(0.3f, 0.6f);
        Anim(1.6f, "Alarma", "Idle");
        float t = 0f;
        while (t < 1.6f) { t += Time.deltaTime; aviso = 0.5f + 0.5f * Mathf.Sin(t * 14f); temblor = 0.6f; yield return null; }
        aviso = 0f;
        listoEn[TipoAtaque.Bolas] = Time.time;   // abre la fase 2 con una lluvia de bolas
        rutina = StartCoroutine(RutinaIdle(0.3f));
    }

    // ---------------------------------------------------------------- Utilidades

    private void MirarJugador()
    {
        if (jugador == null) return;
        float dx = jugador.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.3f) Mirar(dx < 0f);
    }

    // La imagen mira a la derecha (el arma apunta a la derecha): flipX cuando mira a la izquierda
    private void Mirar(bool izquierda)
    {
        mirandoIzquierda = izquierda;
        if (spriteRenderer != null) spriteRenderer.flipX = izquierda;
        ColocarBoquilla();
    }

    private void OnDrawGizmosSelected()
    {
        float d = mirandoIzquierda ? -1f : 1f;
        Vector2 b = (Vector2)transform.position + new Vector2(boquilla.x * d, boquilla.y);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireCube(b + new Vector2(d * alcanceLlamarada * 0.5f, -altoLlamarada * 0.25f), new Vector3(alcanceLlamarada, altoLlamarada));
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere((Vector2)transform.position + new Vector2(salidaBolas.x * d, salidaBolas.y), 0.2f);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube((Vector2)transform.position + new Vector2(golpeCentro.x * d, golpeCentro.y), golpeTamano);
    }
}
