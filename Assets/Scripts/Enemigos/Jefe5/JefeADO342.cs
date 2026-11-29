using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Jefe final (Nivel 5): "ADO-342", sentado en su trono. No se mueve en toda la pelea: solo llama
// oleadas de enemigos. Se le daña en el círculo rojo de la frente (PuntoDebilJefe) en cualquier
// momento de la pelea; mientras está EXPUESTO (el ojo se abre y brilla) recibe daño extra.
// Ciclo: Alarma → Oleada (espera a que mueran o a que pase el tiempo límite) → Expuesto → ...
// Fase 2 (50%): tinte rojo, oleadas de la lista de fase 2 y menos tiempo expuesto.
public class JefeADO342 : JefeBase
{
    public enum Estado { Inactivo, Alarma, Oleada, Expuesto, Muerte }

    [Serializable]
    public class Oleada
    {
        public int robots;
        public int drones;
        public int voladores;
        public int kamikazes;
    }

    [Header("Nombre (barra de vida)")]
    [SerializeField] private string nombre = "ADO-342";

    [Header("Vida")]
    [Tooltip("Una bala del jugador hace 10. 300 = 30 balas en la frente")]
    [SerializeField] private float vidaMaxima = 300f;
    [Range(0f, 1f)] [SerializeField] private float umbralFase2 = 0.5f;
    [SerializeField] private Color tinteFase2 = new Color(1f, 0.6f, 0.6f);
    [SerializeField] private float pulsoFase2 = 1.2f;

    [Header("Oleadas")]
    [SerializeField] private Oleada[] oleadasFase1 =
    {
        new Oleada { robots = 2, drones = 1 },
        new Oleada { kamikazes = 4, voladores = 1 },
        new Oleada { robots = 1, drones = 1, voladores = 1 },
    };
    [SerializeField] private Oleada[] oleadasFase2 =
    {
        new Oleada { robots = 2, drones = 1, voladores = 1, kamikazes = 2 },
        new Oleada { kamikazes = 6, voladores = 2 },
        new Oleada { robots = 2, drones = 2, kamikazes = 3 },
    };
    [SerializeField] private GameObject prefabRobot;
    [SerializeField] private GameObject prefabDron;
    [SerializeField] private GameObject prefabVolador;
    [SerializeField] private GameObject prefabKamikaze;
    [Tooltip("Segundos entre un enemigo y el siguiente de la misma oleada")]
    [SerializeField] private float intervaloAparicion = 0.6f;
    [Tooltip("Si la oleada no se termina en este tiempo, el jefe se expone igual")]
    [SerializeField] private float tiempoMaxOleada = 30f;
    [Tooltip("Distancia a las paredes de la arena donde aparecen los enemigos")]
    [SerializeField] private float margenAparicion = 1.8f;
    [SerializeField] private float alturaRobots = 1.8f;
    [SerializeField] private float alturaVoladores = 6.5f;
    [SerializeField] private float alturaKamikazes = 0.2f;
    [SerializeField] private int maxEnemigosVivos = 7;

    [Header("Expuesto")]
    [SerializeField] private float duracionAlarma = 1.3f;
    [SerializeField] private float duracionExpuesto = 6f;
    [SerializeField] private float duracionExpuestoFase2 = 4.5f;
    [Tooltip("Multiplicador de daño mientras está expuesto (1 = igual que el resto del tiempo)")]
    [SerializeField] private float multiplicadorExpuesto = 2f;

    [Header("Referencias")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [Tooltip("Brillo rojo del ojo (se enciende cuando está expuesto)")]
    [SerializeField] private SpriteRenderer brilloOjo;
    [SerializeField] private ParticleSystem humoDanio;
    [SerializeField] private Transform frente;
    [SerializeField] private GameObject prefabExplosion;

    [Header("Sonidos (opcionales)")]
    [SerializeField] private AudioClip sonidoAlarma;
    [SerializeField] private AudioClip sonidoExpuesto;
    [SerializeField] private AudioClip sonidoMuerte;

    public override string Nombre => nombre;
    public override float Vida => vida;
    public override float VidaMaxima => vidaMaxima;
    public override bool EnFase2 => fase2;
    public Estado EstadoActual => estado;
    public bool Expuesto => estado == Estado.Expuesto;

    private static readonly int IdFlash = Shader.PropertyToID("_FlashAmount");
    private static readonly int IdTinte = Shader.PropertyToID("_Tint");

    private MaterialPropertyBlock mpb;
    private Transform visual;
    private Vector3 visualBase;
    private Estado estado = Estado.Inactivo;
    private float vida;
    private bool fase2;
    private float flash, temblor, brillo;
    private float limiteIzq = 393f, limiteDer = 415f;
    private int indiceOleada;
    private bool ladoDerecho;
    private readonly List<GameObject> enemigos = new List<GameObject>();
    private Coroutine rutina;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        visual = spriteRenderer != null ? spriteRenderer.transform : transform;
        visualBase = visual.localPosition;
        mpb = new MaterialPropertyBlock();
        vida = vidaMaxima;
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
        AvisarVida(vida, vidaMaxima);
        rutina = StartCoroutine(RutinaCombate());
    }

    public override void Reiniciar()
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
        foreach (GameObject e in enemigos) if (e != null) Destroy(e);
        enemigos.Clear();
        estado = Estado.Inactivo;
        vida = vidaMaxima;
        fase2 = false;
        indiceOleada = 0;
        flash = temblor = brillo = 0f;
        visual.localPosition = visualBase;
        visual.localRotation = Quaternion.identity;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        if (humoDanio != null) humoDanio.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        AvisarVida(vida, vidaMaxima);
    }

    // ---------------------------------------------------------------- Daño

    // El cuerpo no recibe nada: solo la frente (ver RecibirEnFrente)
    public override void TakeDamage(float amount) => RecibirEnFrente(amount);
    public override void RecibirDanioExplosion(float amount) => RecibirEnFrente(amount);

    public void RecibirEnFrente(float amount)
    {
        if (estado == Estado.Inactivo || estado == Estado.Muerte) return;
        if (estado == Estado.Expuesto) amount *= multiplicadorExpuesto;
        vida = Mathf.Max(0f, vida - amount);
        flash = 1f;
        temblor = Mathf.Max(temblor, 0.4f);
        AvisarVida(vida, vidaMaxima);
        if (vida <= 0f) { Morir(); return; }
        if (!fase2 && vida <= vidaMaxima * umbralFase2)
        {
            fase2 = true;
            indiceOleada = 0;
            if (humoDanio != null) humoDanio.Play(true);
            CameraFollow.Shake(0.3f, 0.5f);
        }
    }

    private void Morir()
    {
        if (rutina != null) StopCoroutine(rutina);
        rutina = null;
        estado = Estado.Muerte;
        // Al caer el jefe, sus robots se apagan (explotan)
        foreach (GameObject e in enemigos)
        {
            if (e == null) continue;
            var d = e.GetComponent<IDamageable>();
            if (d != null) d.TakeDamage(99999f); else Destroy(e);
        }
        enemigos.Clear();
        SoundFX.Play(sonidoMuerte);
        AvisarDerrota();
        StartCoroutine(RutinaMuerte());
    }

    private IEnumerator RutinaMuerte()
    {
        Bounds b = spriteRenderer != null ? spriteRenderer.bounds : new Bounds(transform.position, Vector3.one * 6f);
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = new Vector3(Random.Range(b.min.x + 1f, b.max.x - 1f), Random.Range(b.min.y + 1f, b.max.y - 1f), 0f);
            Explosion(p, Random.Range(0.6f, 1f));
            CameraFollow.Shake(0.25f, 0.25f);
            temblor = 1f;
            flash = 0.8f;
            yield return new WaitForSeconds(0.25f);
        }
        if (frente != null) Explosion(frente.position, 1.4f);
        CameraFollow.Shake(0.6f, 0.7f);
        brillo = 0f;
        if (spriteRenderer != null) spriteRenderer.color = new Color(0.35f, 0.32f, 0.32f);
        if (humoDanio != null) humoDanio.Play(true);
        // Se desploma un poco en el trono
        Vector3 desde = visual.localPosition;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            visual.localPosition = desde + Vector3.down * 0.25f * Mathf.SmoothStep(0f, 1f, t / 0.8f);
            yield return null;
        }
    }

    private void Explosion(Vector3 pos, float escala)
    {
        if (prefabExplosion == null) return;
        var e = Instantiate(prefabExplosion, pos, Quaternion.identity);
        e.transform.localScale = Vector3.one * escala;
    }

    // ---------------------------------------------------------------- Ciclo de la pelea

    private IEnumerator RutinaCombate()
    {
        while (estado != Estado.Muerte)
        {
            // Alarma: el ojo parpadea y llama a sus robots
            estado = Estado.Alarma;
            SoundFX.Play(sonidoAlarma);
            CameraFollow.Shake(0.2f, 0.4f);
            for (float t = 0f; t < duracionAlarma; t += Time.deltaTime)
            {
                brillo = Mathf.Repeat(t * 4f, 1f) > 0.5f ? 0.6f : 0f;
                temblor = 0.3f;
                yield return null;
            }
            brillo = 0f;

            // Oleada
            estado = Estado.Oleada;
            Oleada[] lista = fase2 ? oleadasFase2 : oleadasFase1;
            Oleada o = lista.Length > 0 ? lista[indiceOleada % lista.Length] : new Oleada();
            indiceOleada++;
            yield return StartCoroutine(SoltarOleada(o));
            float limite = Time.time + tiempoMaxOleada;
            while (EnemigosVivos() > 0 && Time.time < limite) yield return null;
            yield return new WaitForSeconds(0.6f);

            // Expuesto: el ojo se abre y recibe daño extra
            estado = Estado.Expuesto;
            SoundFX.Play(sonidoExpuesto);
            float fin = Time.time + (fase2 ? duracionExpuestoFase2 : duracionExpuesto);
            while (Time.time < fin)
            {
                float queda = fin - Time.time;
                // Los últimos 1.2 s parpadea para avisar que se va a cerrar
                brillo = queda > 1.2f ? 0.75f + 0.25f * Mathf.Sin(Time.time * 6f) : (Mathf.Repeat(queda * 6f, 1f) > 0.5f ? 1f : 0.2f);
                yield return null;
            }
            brillo = 0f;
        }
    }

    // Los enemigos aparecen por los dos lados de la arena, alternando
    private IEnumerator SoltarOleada(Oleada o)
    {
        var cola = new List<(GameObject prefab, float y)>();
        for (int i = 0; i < o.robots; i++) cola.Add((prefabRobot, alturaRobots));
        for (int i = 0; i < o.drones; i++) cola.Add((prefabDron, alturaVoladores));
        for (int i = 0; i < o.voladores; i++) cola.Add((prefabVolador, alturaVoladores));
        for (int i = 0; i < o.kamikazes; i++) cola.Add((prefabKamikaze, alturaKamikazes));
        foreach (var (prefab, y) in cola)
        {
            if (prefab == null) continue;
            while (EnemigosVivos() >= maxEnemigosVivos) yield return null;
            ladoDerecho = !ladoDerecho;
            float x = ladoDerecho ? limiteDer - margenAparicion : limiteIzq + margenAparicion;
            enemigos.Add(Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity));
            yield return new WaitForSeconds(intervaloAparicion);
        }
    }

    private int EnemigosVivos()
    {
        enemigos.RemoveAll(e => e == null || !e.activeInHierarchy);
        return enemigos.Count;
    }

    // ---------------------------------------------------------------- Aspecto

    private void Update()
    {
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 8f);
        temblor = Mathf.MoveTowards(temblor, 0f, Time.deltaTime * 2f);

        if (estado != Estado.Muerte)
            visual.localPosition = visualBase + (temblor > 0f ? (Vector3)(Random.insideUnitCircle * 0.06f * temblor) : Vector3.zero);

        if (brilloOjo != null)
        {
            Color c = brilloOjo.color;
            c.a = Mathf.MoveTowards(c.a, brillo, Time.deltaTime * 6f);
            brilloOjo.color = c;
            brilloOjo.transform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.time * 8f)) * brilloEscalaBase;
        }

        if (spriteRenderer == null) return;
        spriteRenderer.GetPropertyBlock(mpb);
        mpb.SetFloat(IdFlash, flash * 0.6f);
        Color tinte = Color.white;
        if (fase2 && estado != Estado.Muerte)
        {
            float k = Mathf.Sin(Time.time * pulsoFase2 * Mathf.PI * 2f) * 0.5f + 0.5f;
            tinte = Color.Lerp(Color.white, tinteFase2, k);
        }
        mpb.SetColor(IdTinte, tinte);
        spriteRenderer.SetPropertyBlock(mpb);
    }

    [SerializeField] private float brilloEscalaBase = 1f;

    private void OnDrawGizmosSelected()
    {
        if (frente == null) return;
        Gizmos.color = Color.red;
        var c = frente.GetComponent<CircleCollider2D>();
        Gizmos.DrawWireSphere(frente.position, c != null ? c.radius * frente.lossyScale.x : 0.4f);
    }
}
