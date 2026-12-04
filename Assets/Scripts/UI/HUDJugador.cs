using UnityEngine;
using UnityEngine.UI;

// HUD del jugador arriba a la izquierda: retrato con marco, nombre, corazones y barra de vida.
//  - Cada corazón es una vida. El corazón actual se ve más grande y tiembla cuando su vida está por acabarse.
//  - La barra verde es la vida del corazón actual.
//  - El retrato cambia a uno más golpeado conforme pierde corazones.
// Los datos del personaje (nombre, marco, retratos) salen del componente PerfilHUD del jugador.
// La UI se arma por código al iniciar; las medidas están en píxeles de una pantalla de 1920x1080.
public class HUDJugador : MonoBehaviour
{
    [Header("Sprites comunes")]
    [SerializeField] private Sprite corazonLleno;
    [SerializeField] private Sprite corazonVacio;
    [SerializeField] private Sprite barraMarco;


    [SerializeField] private Font fuente;   // Vacío = fuente por defecto de Unity

    [Header("Posición y tamaño")]
    [SerializeField] private Vector2 margen = new Vector2(24f, 20f);
    [Tooltip("Escala de todo el HUD")]
    [SerializeField] private float escala = 1f;

    [Header("Corazones")]
    [SerializeField] private float tamanoCorazon = 34f;
    [SerializeField] private float separacionCorazones = 46f;
    [Tooltip("Qué tanto más grande se ve el corazón actual")]
    [SerializeField] private float escalaCorazonActual = 1.3f;
    [Tooltip("Debajo de esta fracción de vida, el corazón actual tiembla")]
    [Range(0f, 1f)]
    [SerializeField] private float umbralTemblor = 0.25f;
    [Tooltip("Píxeles que se mueve el corazón al temblar (en el mínimo de vida)")]
    [SerializeField] private float intensidadTemblor = 3f;
    [SerializeField] private float velocidadTemblor = 45f;

    [Header("Barra de vida")]
    [Tooltip("Qué tan rápido baja o sube la barra hacia la vida real")]
    [SerializeField] private float velocidadBarra = 6f;

    private PlayerHealth jugador;
    private PerfilHUD perfil;

    private RectTransform placa;
    private Image marcoImg;
    private Image retratoImg;
    private Text nombreTxt;
    private Image barraImg;
    private Image[] corazones;
    private RectTransform[] corazonesRT;
    private Vector2[] posicionesCorazones;

    private float barraMostrada = 1f;
    private int retratoActual = -1;

    private void Awake()
    {
        CrearUI();
    }

    private void Update()
    {
        if (jugador == null || perfil == null) BuscarJugador();
        if (jugador == null) return;

        int maximos = jugador.CorazonesMaximos;
        int restantes = jugador.Corazones;
        float fraccion = jugador.VidaMaxima > 0f ? Mathf.Clamp01(jugador.Vida / jugador.VidaMaxima) : 0f;

        ActualizarCorazones(maximos, restantes, fraccion);

        // Barra: baja suave hacia la vida real; al reaparecer (vida llena) sube igual de suave
        barraMostrada = Mathf.MoveTowards(barraMostrada, fraccion, velocidadBarra * Time.deltaTime * Mathf.Max(0.15f, Mathf.Abs(barraMostrada - fraccion)));
        barraImg.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 192f * barraMostrada);
        barraImg.color = fraccion <= umbralTemblor ? new Color32(255, 112, 86, 255) : new Color32(117, 221, 193, 255);

        ActualizarRetrato(maximos, restantes);
    }

    private void BuscarJugador()
    {
        GameObject go = GameObject.FindWithTag("Player");
        if (go == null) return;

        jugador = go.GetComponent<PlayerHealth>();
        perfil = go.GetComponent<PerfilHUD>();
        retratoActual = -1;

        if (perfil != null)
        {
            nombreTxt.text = perfil.Nombre.ToUpperInvariant();
            if (perfil.Marco != null) marcoImg.sprite = perfil.Marco;
        }
        if (jugador != null) barraMostrada = jugador.VidaMaxima > 0f ? jugador.Vida / jugador.VidaMaxima : 1f;
    }

    private void ActualizarCorazones(int maximos, int restantes, float fraccion)
    {
        float ancho = Mathf.Max(278f, 118f + (Mathf.Min(maximos, MaxCorazones) - 1) * separacionCorazones);
        if (placa.sizeDelta.x != ancho) placa.sizeDelta = new Vector2(ancho, 120f);
        int actual = restantes - 1;   // el corazón que se está gastando
        bool tiembla = fraccion <= umbralTemblor && !jugador.EstaMuerto;

        for (int i = 0; i < corazones.Length; i++)
        {
            bool visible = i < maximos;
            corazones[i].enabled = visible;
            if (!visible) continue;

            corazones[i].sprite = i < restantes ? corazonLleno : corazonVacio;

            bool esActual = i == actual;
            corazonesRT[i].localScale = Vector3.one * (esActual ? escalaCorazonActual : 1f);

            Vector2 desplazamiento = Vector2.zero;
            if (esActual && tiembla)
            {
                // Más fuerte mientras menos vida queda
                float fuerza = intensidadTemblor * Mathf.Lerp(1f, 0.4f, umbralTemblor > 0f ? fraccion / umbralTemblor : 0f);
                float t = Time.unscaledTime * velocidadTemblor;
                desplazamiento = new Vector2(Mathf.Sin(t) * fuerza, Mathf.Sin(t * 1.37f + 1f) * fuerza * 0.6f);
            }
            corazonesRT[i].anchoredPosition = posicionesCorazones[i] + desplazamiento;
        }
    }

    private void ActualizarRetrato(int maximos, int restantes)
    {
        if (perfil == null || perfil.RetratosDanio == null || perfil.RetratosDanio.Length == 0) return;

        Sprite[] retratos = perfil.RetratosDanio;
        // Con todos los corazones: el retrato sano. Con el último: el más golpeado.
        int perdidos = Mathf.Clamp(maximos - restantes, 0, maximos);
        int indice = maximos > 1
            ? Mathf.RoundToInt((float)perdidos / (maximos - 1) * (retratos.Length - 1))
            : 0;
        indice = Mathf.Clamp(indice, 0, retratos.Length - 1);

        if (indice == retratoActual) return;
        retratoActual = indice;
        retratoImg.sprite = retratos[indice];
        retratoImg.enabled = retratoImg.sprite != null;
    }

    // ---------------------------------------------------------------- Construcción

    private const int MaxCorazones = 8;

    private void CrearUI()
    {
        Font f = fuente != null ? fuente : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvasGO = new GameObject("HUDJugador_Canvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;   // debajo de la barra del jefe, los indicadores y la intro
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var grupo = canvasGO.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = false;
        grupo.interactable = false;

        // Contenedor anclado arriba a la izquierda. Coordenadas internas: origen arriba-izquierda, y hacia abajo.
        var cont = new GameObject("HUD", typeof(RectTransform)).GetComponent<RectTransform>();
        cont.SetParent(canvasGO.transform, false);
        cont.anchorMin = cont.anchorMax = new Vector2(0f, 1f);
        cont.pivot = new Vector2(0f, 1f);
        cont.anchoredPosition = new Vector2(margen.x, -margen.y);
        cont.sizeDelta = new Vector2(420f, 180f);
        cont.localScale = Vector3.one * escala;

        var soporte = new GameObject("Placa de estado", typeof(RectTransform), typeof(PlacaHUD));
        placa = soporte.GetComponent<RectTransform>();
        placa.SetParent(cont, false);
        placa.anchorMin = placa.anchorMax = placa.pivot = new Vector2(0f, 1f);
        placa.anchoredPosition = new Vector2(104f, -20f);
        placa.sizeDelta = new Vector2(278f, 120f);
        soporte.GetComponent<PlacaHUD>().raycastTarget = false;
        var nombreGO = new GameObject("Nombre", typeof(RectTransform), typeof(Text));
        var nombreRT = nombreGO.GetComponent<RectTransform>();
        nombreRT.SetParent(placa, false);
        nombreRT.anchorMin = new Vector2(0f, 1f);
        nombreRT.anchorMax = Vector2.one;
        nombreRT.offsetMin = new Vector2(47f, -50f);
        nombreRT.offsetMax = new Vector2(-47f, -2f);
        nombreTxt = nombreGO.GetComponent<Text>();
        nombreTxt.font = f;
        nombreTxt.fontSize = 28;
        nombreTxt.fontStyle = FontStyle.Normal;
        nombreTxt.color = new Color32(244, 239, 228, 255);
        nombreTxt.alignment = TextAnchor.MiddleLeft;
        nombreTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
        nombreTxt.verticalOverflow = VerticalWrapMode.Overflow;
        nombreTxt.raycastTarget = false;
        nombreTxt.text = "";

        // Marco hexagonal y retrato encima
        marcoImg = CrearImagen("Marco", cont, null, Vector2.zero, new Vector2(138f, 174f));
        retratoImg = CrearImagen("Retrato", cont, null, new Vector2(12.5f, 14f), new Vector2(113f, 146f));
        retratoImg.enabled = false;

        // Corazones (pivote al centro para que crezcan y tiemblen en su lugar)
        corazones = new Image[MaxCorazones];
        corazonesRT = new RectTransform[MaxCorazones];
        posicionesCorazones = new Vector2[MaxCorazones];
        for (int i = 0; i < MaxCorazones; i++)
        {
            Vector2 centro = new Vector2(168f + i * separacionCorazones, -96f);
            var img = CrearImagen("Corazon" + (i + 1), cont, corazonLleno, Vector2.zero, new Vector2(tamanoCorazon, tamanoCorazon));
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition = centro;
            corazones[i] = img;
            corazonesRT[i] = img.rectTransform;
            posicionesCorazones[i] = centro;
            img.enabled = false;
        }

        // Barra de vida: marco oscuro y relleno verde que se recorta de derecha a izquierda
        CrearImagen("BarraMarco", cont, barraMarco, new Vector2(150f, 119f), new Vector2(198f, 14f)).color = new Color32(108, 119, 135, 255);
        barraImg = CrearImagen("BarraRelleno", cont, null, new Vector2(153f, 122f), new Vector2(192f, 8f));
        barraImg.color = new Color32(117, 221, 193, 255);
    }

    // Imagen con origen arriba-izquierda dentro del contenedor (posicion.y hacia abajo)
    private static Image CrearImagen(string nombre, RectTransform padre, Sprite sprite, Vector2 posicion, Vector2 tamano)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(posicion.x, -posicion.y);
        rt.sizeDelta = tamano;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = false;
        img.raycastTarget = false;
        return img;
    }
}
