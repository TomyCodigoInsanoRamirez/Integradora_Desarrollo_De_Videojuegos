using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class EnemyRobot : MonoBehaviour, IDamageable
{
    [Header("Vida")]
    [SerializeField] private float maxHealth = 30f;

    [Header("Patrulla")]
    [SerializeField] private float patrolDistance = 3f;
    [SerializeField] private float patrolSpeed = 2f;

    [Header("Detección")]
    [SerializeField] private float detectionRadius = 10f;
    [SerializeField] private LayerMask playerLayer;

    [Header("Disparo")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private float bulletSpeed = 20f;
    [Tooltip("Segundos que dura la parte de disparos del sonido de ráfaga (sin contar el eco final). La animación de disparo se ajusta a esta duración y cada cuadro con fogonazo lanza una bala.")]
    [SerializeField] private float rafagaDuracion = 1.8f;
    [SerializeField] private float burstPause = 2f;
    [Tooltip("Al detectar al jugador espera un tiempo al azar entre estos dos valores (segundos) antes de la primera ráfaga, para que el jugador alcance a cubrirse o moverse")]
    [SerializeField, Min(0f)] private float reaccionMinima = 0.25f;
    [SerializeField, Min(0f)] private float reaccionMaxima = 0.5f;

    [Header("Embestida (con poca vida)")]
    [Tooltip("Fracción de la vida máxima por debajo de la cual el robot empieza a embestir (0.35 = 35%)")]
    [SerializeField, Range(0f, 1f)] private float umbralEmbestida = 0.35f;
    [Tooltip("Segundos que se queda quieto parpadeando en rojo antes de lanzarse: es el aviso para que el jugador salte o se aparte")]
    [SerializeField] private float avisoEmbestida = 0.45f;
    [SerializeField] private float velocidadEmbestida = 10f;
    [Tooltip("Segundos máximos que dura una embestida si no choca con nada")]
    [SerializeField] private float duracionMaximaEmbestida = 1.1f;
    [Tooltip("Segundos que queda aturdido al terminar la embestida (momento ideal para que el jugador lo remate)")]
    [SerializeField] private float recuperacionEmbestida = 0.9f;
    [SerializeField] private float danioEmbestida = 25f;
    [Tooltip("Solo embiste si el jugador está más o menos a su altura; si está arriba en una plataforma, le sigue disparando")]
    [SerializeField] private float alturaMaximaParaEmbestir = 1.5f;
    [SerializeField] private Color colorFuria = new Color(1f, 0.55f, 0.55f);

    [Header("Animación")]
    [SerializeField] private Animator animator;
    [SerializeField] private bool walkSpriteFacesLeftByDefault = false;
    [SerializeField] private bool shootSpriteFacesLeftByDefault = true;

    [Header("Ajuste visual (corrige el salto entre animaciones)")]
    [Tooltip("Transform que contiene el SpriteRenderer/Animator. Si lo dejas vacío, usa este mismo GameObject (sin corrección posible).")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Vector2 walkVisualOffset = Vector2.zero;
    [SerializeField] private Vector2 shootVisualOffset = Vector2.zero;

    [Header("Sonidos")]
    [Tooltip("Suena al empezar cada ráfaga")]
    [SerializeField] private AudioClip rafagaSound;

    private static readonly int IsShootingHash = Animator.StringToHash("IsShooting");
    private const string DisparoStateName = "Disparo";

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector2 spawnPosition;
    private int patrolDirection = 1;
    private Transform player;
    private bool facingLeft;
    private float fireCooldown;
    private bool bursting;
    private float burstEndTime;
    private float health;
    private Vector3 firePointLocal;
    private AudioSource audioSource;
    private Collider2D col;
    private SaltoDeObstaculo salto;

    private enum Embestida { Ninguna, Aviso, Corriendo, Recuperacion }
    private Embestida embestida = Embestida.Ninguna;
    private float embestidaFin;
    private int embestidaDir;
    private bool embestidaGolpeo;
    private Color colorBase = Color.white;
    private readonly RaycastHit2D[] rayHits = new RaycastHit2D[8];
    private ContactFilter2D filtroRayos = ContactFilter2D.noFilter;

    private bool Furioso => health <= maxHealth * umbralEmbestida;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (visualRoot == null) visualRoot = transform;
        spriteRenderer = visualRoot.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = visualRoot.GetComponent<Animator>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (firePoint != null) firePointLocal = firePoint.localPosition;
        // Fuente propia: si el robot muere a mitad de la ráfaga, el sonido se corta junto con las balas
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        spawnPosition = transform.position;
        health = maxHealth;
        col = GetComponent<Collider2D>();
        salto = new SaltoDeObstaculo(col);
        if (spriteRenderer != null) colorBase = spriteRenderer.color;
    }

    private void Update()
    {
        if (salto.Continuar()) return;
        Collider2D hit = Physics2D.OverlapCircle(transform.position, detectionRadius, playerLayer);
        bool loVeia = player != null;
        player = (hit != null && hit.CompareTag("Player")) ? hit.transform : null;

        // Recién lo detecta: apunta un momento antes de disparar
        if (player != null && !loVeia && !bursting)
            fireCooldown = Mathf.Max(fireCooldown, Random.Range(reaccionMinima, reaccionMaxima));

        if (embestida != Embestida.Ninguna)
        {
            ActualizarEmbestida();
        }
        else if (!bursting && player != null && Furioso && PuedeEmbestir())
        {
            EmpezarEmbestida();
        }
        else if (bursting)
        {
            // Una ráfaga empezada se termina aunque el jugador salga del radio
            if (player != null) FacePlayer();
            else rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            if (Time.time >= burstEndTime)
            {
                bursting = false;
                fireCooldown = burstPause;
            }
        }
        else if (player != null)
        {
            int direccion = player.position.x < transform.position.x ? -1 : 1;
            if (salto.Intentar(direccion, patrolSpeed)) return;
            FacePlayer();

            fireCooldown -= Time.deltaTime;
            if (fireCooldown <= 0f) StartBurst();
        }
        else
        {
            Patrol();
        }

        UpdateAnimator();
        ActualizarColor();
    }

    // ---------- Embestida ----------

    private bool PuedeEmbestir()
    {
        // Compara los pies de ambos (parte baja del collider): los pivotes no sirven porque
        // el del robot está en su centro y el del jugador en sus pies
        Collider2D playerCol = player.GetComponent<Collider2D>();
        float piesJugador = playerCol != null ? playerCol.bounds.min.y : player.position.y;
        if (Mathf.Abs(piesJugador - col.bounds.min.y) > alturaMaximaParaEmbestir) return false;
        int dir = player.position.x < transform.position.x ? -1 : 1;
        return HaySueloAdelante(dir) && !HayParedAdelante(dir);
    }

    private void EmpezarEmbestida()
    {
        embestida = Embestida.Aviso;
        embestidaFin = Time.time + avisoEmbestida;
        embestidaDir = player.position.x < transform.position.x ? -1 : 1;
        embestidaGolpeo = false;
        facingLeft = embestidaDir < 0;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        ApplyVisual(walkSpriteFacesLeftByDefault, walkVisualOffset);
    }

    private void ActualizarEmbestida()
    {
        switch (embestida)
        {
            case Embestida.Aviso:
                // Sigue mirando al jugador mientras avisa, pero sin moverse
                if (player != null) embestidaDir = player.position.x < transform.position.x ? -1 : 1;
                facingLeft = embestidaDir < 0;
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                ApplyVisual(walkSpriteFacesLeftByDefault, walkVisualOffset);
                if (Time.time >= embestidaFin)
                {
                    embestida = Embestida.Corriendo;
                    embestidaFin = Time.time + duracionMaximaEmbestida;
                }
                break;

            case Embestida.Corriendo:
                // La dirección queda fija al lanzarse: si el jugador lo esquiva, el robot se pasa de largo
                if (Time.time >= embestidaFin || !HaySueloAdelante(embestidaDir) || HayParedAdelante(embestidaDir))
                {
                    TerminarEmbestida();
                    break;
                }
                rb.linearVelocity = new Vector2(embestidaDir * velocidadEmbestida, rb.linearVelocity.y);
                ApplyVisual(walkSpriteFacesLeftByDefault, walkVisualOffset);
                RevisarGolpeEmbestida();
                break;

            case Embestida.Recuperacion:
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (Time.time >= embestidaFin)
                {
                    embestida = Embestida.Ninguna;
                    // Si el jugador se alejó o se subió a algo, le dispara pronto
                    fireCooldown = Mathf.Min(fireCooldown, reaccionMaxima);
                }
                break;
        }
    }

    private void TerminarEmbestida()
    {
        embestida = Embestida.Recuperacion;
        embestidaFin = Time.time + recuperacionEmbestida;
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    private void RevisarGolpeEmbestida()
    {
        if (embestidaGolpeo) return;

        Bounds b = col.bounds;
        Collider2D hit = Physics2D.OverlapBox(b.center + Vector3.right * (embestidaDir * 0.2f), b.size, 0f, playerLayer);
        if (hit == null || !hit.CompareTag("Player")) return;

        PlayerHealth hp = hit.GetComponent<PlayerHealth>();
        if (hp != null) hp.TakeDamage(danioEmbestida);
        embestidaGolpeo = true;
        CameraFollow.Shake(0.25f, 0.2f);

        // Empuja al jugador en la dirección del golpe
        Rigidbody2D prb = hit.attachedRigidbody;
        if (prb != null) prb.linearVelocity = new Vector2(embestidaDir * 8f, 5f);

        TerminarEmbestida();
    }

    // Evita que se tire por un barranco, al agua o al ácido
    private bool HaySueloAdelante(int dir)
    {
        Bounds b = col.bounds;
        Vector2 origen = new Vector2(b.center.x + dir * (b.extents.x + 0.3f), b.min.y + 0.1f);
        return PrimerSolido(origen, Vector2.down, 1.2f);
    }

    private bool HayParedAdelante(int dir)
    {
        Bounds b = col.bounds;
        Vector2 origen = new Vector2(b.center.x, b.center.y);
        return PrimerSolido(origen, dir < 0 ? Vector2.left : Vector2.right, b.extents.x + 0.25f);
    }

    // Raycast que ignora triggers, al propio robot, al jugador y a otros enemigos
    private bool PrimerSolido(Vector2 origen, Vector2 dir, float distancia)
    {
        int n = Physics2D.Raycast(origen, dir, filtroRayos, rayHits, distancia);
        for (int i = 0; i < n; i++)
        {
            Collider2D c = rayHits[i].collider;
            if (c.isTrigger || c.attachedRigidbody == rb || c.CompareTag("Player")) continue;
            if (c.GetComponentInParent<IDamageable>() != null) continue;
            return true;
        }
        return false;
    }

    private void ActualizarColor()
    {
        if (spriteRenderer == null) return;

        Color c = colorBase;
        if (embestida == Embestida.Aviso)
            c = Mathf.Repeat(Time.time * 10f, 1f) > 0.5f ? Color.red : colorBase;
        else if (Furioso)
            c = colorFuria;
        spriteRenderer.color = c;
    }

    private void StartBurst()
    {
        bursting = true;
        burstEndTime = Time.time + rafagaDuracion;

        if (rafagaSound != null)
        {
            audioSource.clip = rafagaSound;
            audioSource.Play();
        }

        if (animator == null) return;

        // Ajusta la velocidad para que la animación completa dure lo mismo que los disparos del sonido
        animator.speed = 1f;
        animator.Play(DisparoStateName, 0, 0f);
        animator.Update(0f);
        float clipLength = animator.GetCurrentAnimatorStateInfo(0).length;
        animator.speed = clipLength / rafagaDuracion;
    }

    private void UpdateAnimator()
    {
        if (animator == null) return;

        if (embestida != Embestida.Ninguna)
        {
            // Usa la animación de caminar: quieta en el aviso y la recuperación, acelerada al correr
            animator.SetBool(IsShootingHash, false);
            animator.speed = embestida == Embestida.Corriendo ? 2.2f : 0f;
            return;
        }

        bool shootingMode = bursting || player != null;
        animator.SetBool(IsShootingHash, shootingMode);

        if (!shootingMode)
        {
            animator.speed = 1f;
        }
        else if (!bursting)
        {
            // Entre ráfagas se queda apuntando en el primer cuadro, que no tiene fogonazo
            animator.speed = 0f;
            animator.Play(DisparoStateName, 0, 0f);
        }
    }

    // Lo llaman los eventos de animación de RobotPesado_Disparo en los cuadros con fogonazo
    public void DisparoDesdeAnimacion()
    {
        if (bursting) Shoot();
    }

    private void FacePlayer()
    {
        facingLeft = player.position.x < transform.position.x;
        ApplyVisual(shootSpriteFacesLeftByDefault, shootVisualOffset);
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
    }

    private void Patrol()
    {
        float leftLimit = spawnPosition.x - patrolDistance;
        float rightLimit = spawnPosition.x + patrolDistance;

        if (transform.position.x <= leftLimit) patrolDirection = 1;
        else if (transform.position.x >= rightLimit) patrolDirection = -1;

        rb.linearVelocity = new Vector2(patrolDirection * patrolSpeed, rb.linearVelocity.y);
        facingLeft = patrolDirection < 0;
        ApplyVisual(walkSpriteFacesLeftByDefault, walkVisualOffset);
        salto.Intentar(patrolDirection, patrolSpeed);
    }

    private void ApplyVisual(bool spriteFacesLeftByDefault, Vector2 offset)
    {
        spriteRenderer.flipX = spriteFacesLeftByDefault ? !facingLeft : facingLeft;

        if (facingLeft) offset.x = -offset.x;
        visualRoot.localPosition = offset;

        // El cañón debe quedar del lado hacia el que mira el robot
        if (firePoint != null)
        {
            float x = Mathf.Abs(firePointLocal.x);
            firePoint.localPosition = new Vector3(facingLeft ? -x : x, firePointLocal.y, firePointLocal.z);
        }
    }

    private void Shoot()
    {
        if (bulletPrefab == null || firePoint == null) return;

        Vector2 direction = facingLeft ? Vector2.left : Vector2.right;

        GameObject bulletObj = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
        Bullet bulletScript = bulletObj.GetComponent<Bullet>();
        if (bulletScript != null)
        {
            bulletScript.SetDirection(direction);
            bulletScript.SetSpeed(bulletSpeed);
            bulletScript.SetIsEnemyBullet(true);
        }
    }

    public void TakeDamage(float amount)
    {
        health -= amount;

        if (health <= 0f)
        {
            Destroy(gameObject);
        }
    }

    private void OnValidate()
    {
        if (reaccionMaxima < reaccionMinima) reaccionMaxima = reaccionMinima;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        Gizmos.color = Color.cyan;
        Vector3 pos = Application.isPlaying ? (Vector3)spawnPosition : transform.position;
        Gizmos.DrawLine(pos + Vector3.left * patrolDistance, pos + Vector3.right * patrolDistance);
    }
}
