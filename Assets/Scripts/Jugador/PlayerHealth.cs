using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Vida del jugador con corazones. Cada corazón es una vida: al morir pierde uno y reaparece
// en el último punto de suelo seguro donde estuvo parado, con unos segundos de invulnerabilidad.
// Cuando ya no le quedan corazones, se reinicia el nivel (y vuelve a empezar con todos).
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;

    [Header("Corazones")]
    [Tooltip("Corazones con los que empieza cada nivel")]
    [SerializeField] private int corazonesIniciales = 4;

    [Header("Muerte y reaparición")]
    [Tooltip("Segundos que el jugador queda oculto antes de reaparecer")]
    [SerializeField] private float esperaReaparicion = 1.2f;
    [Tooltip("Segundos desde que pierde el último corazón hasta que se reinicia el nivel")]
    [SerializeField] private float esperaReinicio = 1.5f;
    [Tooltip("Segundos de invulnerabilidad al reaparecer (parpadea mientras dura)")]
    [SerializeField] private float invulnerabilidadAlReaparecer = 1.5f;

    [Header("Suelo seguro")]
    [Tooltip("Segundos que debe estar parado en el suelo para que ese punto cuente como seguro")]
    [SerializeField] private float tiempoEnSueloParaGuardar = 0.3f;
    [Tooltip("Tras recibir daño, segundos sin guardar puntos (así no se guarda junto a una trampa)")]
    [SerializeField] private float esperaTrasDanio = 1f;

    // Se lanza justo después de que el jugador reaparece
    public static event Action AlReaparecer;

    private float health;
    private int corazones;
    private float invulnerableHasta;
    private SpriteRenderer spriteRenderer;
    private PlayerController controller;
    private Rigidbody2D rb;

    private Vector3 puntoSeguro;
    private float tiempoEnSuelo;
    private float ultimoDanio = -999f;

    public float Vida => health;
    public float VidaMaxima => maxHealth;
    public int Corazones => corazones;
    public int CorazonesMaximos => corazonesIniciales;
    public bool EstaMuerto { get; private set; }

    private void Awake()
    {
        health = maxHealth;
        corazones = corazonesIniciales;
        spriteRenderer = GetComponent<SpriteRenderer>();
        controller = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        puntoSeguro = transform.position;
    }

    private void Update()
    {
        // Parpadeo mientras es invulnerable
        if (spriteRenderer != null && !EstaMuerto)
            spriteRenderer.enabled = Time.time >= invulnerableHasta || Mathf.Repeat(Time.time * 12f, 1f) > 0.35f;

        GuardarPuntoSeguro();
    }

    // Recuerda el último lugar del suelo donde estuvo parado un momento sin recibir daño
    private void GuardarPuntoSeguro()
    {
        if (EstaMuerto || controller == null) return;

        if (!controller.EstaEnSuelo) { tiempoEnSuelo = 0f; return; }

        tiempoEnSuelo += Time.deltaTime;
        if (tiempoEnSuelo >= tiempoEnSueloParaGuardar && Time.time - ultimoDanio >= esperaTrasDanio)
            puntoSeguro = transform.position;
    }

    public void TakeDamage(float amount)
    {
        if (EstaMuerto || Time.time < invulnerableHasta) return;

        health -= amount;
        ultimoDanio = Time.time;

        if (health <= 0f)
        {
            health = 0f;
            Morir();
        }
    }

    // Recupera vida sin pasar del máximo (kit de reparación)
    public void Curar(float amount)
    {
        if (EstaMuerto) return;
        health = Mathf.Min(maxHealth, health + amount);
    }

    private void Revivir()
    {
        EstaMuerto = false;
        health = maxHealth;
        invulnerableHasta = Time.time + invulnerabilidadAlReaparecer;
        tiempoEnSuelo = 0f;
    }

    private void Morir()
    {
        EstaMuerto = true;
        corazones = Mathf.Max(0, corazones - 1);
        Debug.Log("El jugador ha muerto. Corazones restantes: " + corazones);

        // Se oculta mientras espera. La corrutina corre en un objeto aparte porque el jugador se desactiva.
        gameObject.SetActive(false);
        var rutina = new GameObject("ReaparicionJugador").AddComponent<RutinaMuerte>();

        if (corazones > 0) rutina.Reaparecer(this, esperaReaparicion);
        else rutina.ReiniciarNivel(esperaReinicio);
    }

    private void ReaparecerEnPuntoSeguro()
    {
        transform.position = puntoSeguro;
        if (rb != null)
        {
            rb.position = puntoSeguro;
            rb.linearVelocity = Vector2.zero;
        }

        Revivir();
        gameObject.SetActive(true);
        AlReaparecer?.Invoke();
    }

    // Espera y luego reaparece al jugador o recarga la escena
    private class RutinaMuerte : MonoBehaviour
    {
        public void Reaparecer(PlayerHealth jugador, float espera) => StartCoroutine(RutinaReaparecer(jugador, espera));
        public void ReiniciarNivel(float espera) => StartCoroutine(RutinaReiniciar(espera));

        private IEnumerator RutinaReaparecer(PlayerHealth jugador, float espera)
        {
            yield return new WaitForSeconds(espera);
            if (jugador != null) jugador.ReaparecerEnPuntoSeguro();
            Destroy(gameObject);
        }

        private IEnumerator RutinaReiniciar(float espera)
        {
            yield return new WaitForSeconds(espera);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
