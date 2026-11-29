using System.Collections.Generic;
using UnityEngine;

// Fuego del jefe del Nivel 3 (Robot Lanzallamas).
//   - ZonaFuego: daña al jugador mientras está dentro de una caja (llamarada y charcos).
//   - CharcoFuego: fuego en el piso que dura unos segundos y se apaga solo.
//   - BolaFuego: proyectil con gravedad; si toca al jugador lo daña, si llega al piso deja un charco.

// Daño por estar dentro del fuego, con un intervalo para no restar vida cada cuadro
public static class ZonaFuego
{
    private static float proximoDanio;

    public static bool Danar(Vector2 centro, Vector2 tamano, float danio, float intervalo)
    {
        if (Time.time < proximoDanio) return false;
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(centro, tamano, 0f))
        {
            if (!hit.CompareTag("Player")) continue;
            var hp = hit.GetComponent<PlayerHealth>();
            if (hp == null || hp.EstaMuerto) continue;
            hp.TakeDamage(danio);
            proximoDanio = Time.time + intervalo;
            return true;
        }
        return false;
    }
}

public class CharcoFuego : MonoBehaviour
{
    private static readonly List<CharcoFuego> todos = new List<CharcoFuego>();

    [SerializeField] private float duracion = 3f;
    [SerializeField] private float danio = 8f;
    [SerializeField] private float intervaloDanio = 0.5f;
    [SerializeField] private Vector2 zonaTamano = new Vector2(1.8f, 1.1f);

    private float fin;
    private bool apagando;

    public void Configurar(float nuevaDuracion) => duracion = nuevaDuracion;

    private void OnEnable() => todos.Add(this);
    private void OnDisable() => todos.Remove(this);

    private void Start() => fin = Time.time + duracion;

    private void Update()
    {
        if (apagando) return;
        if (Time.time >= fin) { Apagar(); return; }
        ZonaFuego.Danar((Vector2)transform.position + Vector2.up * zonaTamano.y * 0.5f, zonaTamano, danio, intervaloDanio);
    }

    // Deja de emitir y se destruye cuando terminan las partículas
    public void Apagar()
    {
        if (apagando) return;
        apagando = true;
        float resto = 0f;
        foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>())
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            resto = Mathf.Max(resto, ps.main.startLifetime.constantMax);
        }
        Destroy(gameObject, resto + 0.1f);
    }

    public static void ApagarTodos(bool alInstante)
    {
        foreach (CharcoFuego c in todos.ToArray())
        {
            if (c == null) continue;
            if (alInstante) Destroy(c.gameObject);
            else c.Apagar();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * zonaTamano.y * 0.5f, zonaTamano);
    }
}

