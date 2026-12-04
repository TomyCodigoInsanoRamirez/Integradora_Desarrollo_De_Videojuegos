using UnityEngine;

// Salto de desplazamiento de los robots terrestres. La altura depende del obstáculo y de la gravedad del robot.
internal sealed class SaltoDeObstaculo
{
    private readonly Collider2D cuerpo;
    private readonly Rigidbody2D rb;
    private readonly ContactFilter2D filtro;
    private readonly RaycastHit2D[] impactos = new RaycastHit2D[12];
    private readonly ContactPoint2D[] contactos = new ContactPoint2D[12];
    private float velocidadHorizontal;
    private float bordeX;
    private float cimaY;
    private float aterrizajeX;
    private bool saltando;

    public SaltoDeObstaculo(Collider2D cuerpo)
    {
        this.cuerpo = cuerpo;
        rb = cuerpo.attachedRigidbody;
        var solidos = new ContactFilter2D();
        solidos.SetLayerMask(Physics2D.GetLayerCollisionMask(cuerpo.gameObject.layer));
        solidos.useTriggers = false;
        filtro = solidos;
    }

    private bool EnSuelo()
    {
        int total = cuerpo.GetContacts(contactos);
        for (int i = 0; i < total; i++)
            if (contactos[i].normal.y > 0.55f) return true;
        return false;
    }

    public bool Continuar()
    {
        if (!saltando) return false;
        if (rb.linearVelocity.y <= 0.05f && EnSuelo())
        {
            saltando = false;
            return false;
        }
        // En repisas consecutivas, aterrizar antes de empujar contra el escalón siguiente.
        Bounds b = cuerpo.bounds;
        float signo = Mathf.Sign(velocidadHorizontal);
        float destino = aterrizajeX;
        if (rb.linearVelocity.y > 0f && b.min.y < cimaY + 0.03f)
            destino = bordeX - signo * (b.extents.x + 0.02f);
        float restante = Mathf.Max(0f, (destino - b.center.x) * signo);
        float vx = Mathf.Min(Mathf.Abs(velocidadHorizontal), restante / Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(signo * vx, rb.linearVelocity.y);
        return true;
    }

    public bool Intentar(int direccion, float rapidez)
    {
        Bounds b = cuerpo.bounds;
        Vector2 origen = new Vector2(b.center.x, b.min.y + 0.28f);
        float alcance = b.extents.x + Mathf.Clamp(rapidez * 0.25f, 0.55f, 1.8f);
        int total = Physics2D.Raycast(origen, Vector2.right * direccion, filtro, impactos, alcance);
        for (int i = 0; i < total; i++)
        {
            var hit = impactos[i];
            if (hit.collider.attachedRigidbody != null || hit.fraction <= 0f || Mathf.Abs(hit.normal.x) < 0.65f) continue;
            float altura = hit.collider.bounds.max.y - b.min.y;
            if (altura < 0.2f || altura > 2.75f || !EnSuelo()) return false;
            float subida = altura + 0.45f;
            // Consultar solo el espacio sobre la cabeza evita contar la piedra que ya roza el costado.
            Vector2 cabeza = new Vector2(b.center.x, b.max.y + 0.03f);
            int encima = Physics2D.BoxCast(cabeza, new Vector2(b.size.x * 0.94f, 0.02f), 0f,
                Vector2.up, filtro, impactos, subida);
            for (int j = 0; j < encima; j++)
            {
                var techo = impactos[j];
                if (techo.collider.attachedRigidbody == null && techo.normal.y < -0.55f &&
                    !techo.collider.usedByEffector) return false;
            }
            bordeX = hit.point.x;
            cimaY = hit.collider.bounds.max.y;
            aterrizajeX = bordeX + direccion * Mathf.Min(hit.collider.bounds.extents.x, b.extents.x + 0.12f);
            velocidadHorizontal = direccion * rapidez;
            rb.linearVelocity = new Vector2(0f,
                Mathf.Sqrt(2f * Mathf.Abs(Physics2D.gravity.y * rb.gravityScale) * subida));
            saltando = true;
            return true;
        }
        return false;
    }
}
