using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class MenuBackgroundMotion : MonoBehaviour
{
    [SerializeField] private Shader atmosphereShader;
    [SerializeField] private Sprite backgroundWithoutRibbons;
    [SerializeField] private bool reduceMotion;

    private static readonly int MotionTime = Shader.PropertyToID("_MotionTime");
    private Image background;
    private Material previousMaterial;
    private Material atmosphere;
    private RectTransform reflectorRoot;
    private MenuReflectorLayer beam;
    private MenuReflectorLayer wallLight;
    private MenuReflectorLayer upperLeftBeam;
    private MenuReflectorLayer upperLeftWallLight;
    private MenuChimneySmoke smoke;
    private MenuChimneySmoke forestFog;
    private MenuHeadbandRibbons headbandRibbons;
    private Sprite originalBackgroundSprite;
    private Vector3 originalScale;
    private float openedAt;

    private void OnEnable()
    {
        background = GetComponent<Image>();
        originalBackgroundSprite = background.sprite;
        originalScale = transform.localScale;
        openedAt = Time.unscaledTime;

        if (backgroundWithoutRibbons != null && originalBackgroundSprite != null)
        {
            if (headbandRibbons == null)
            {
                RectTransform ribbonLayer = CreateFullSizeRect("Tiras de ambas vendas", transform);
                headbandRibbons = ribbonLayer.gameObject.AddComponent<MenuHeadbandRibbons>();
            }
            headbandRibbons.Configure(originalBackgroundSprite.texture, !reduceMotion);
            headbandRibbons.gameObject.SetActive(true);
            background.sprite = backgroundWithoutRibbons;
        }

        if (reduceMotion || atmosphereShader == null || !atmosphereShader.isSupported) return;

        previousMaterial = background.material;
        atmosphere = new Material(atmosphereShader) { hideFlags = HideFlags.HideAndDontSave };
        background.material = atmosphere;
        if (forestFog == null)
        {
            RectTransform fogLayer = CreateFullSizeRect("Niebla del bosque izquierdo", transform);
            fogLayer.SetAsFirstSibling();
            forestFog = fogLayer.gameObject.AddComponent<MenuChimneySmoke>();
            forestFog.raycastTarget = false;
            forestFog.UseForestFog();
        }
        forestFog.gameObject.SetActive(true);
        CreateReflector();
        if (smoke == null)
        {
            RectTransform smokeLayer = CreateFullSizeRect("Humo de la chimenea", transform);
            smoke = smokeLayer.gameObject.AddComponent<MenuChimneySmoke>();
            smoke.raycastTarget = false;
        }
        smoke.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (reduceMotion) return;

        float elapsed = Time.unscaledTime - openedAt;
        float remaining = 1f - Mathf.Clamp01(elapsed / 1.2f);
        transform.localScale = originalScale * (1f + 0.03f * (1f - remaining * remaining * remaining));
        if (atmosphere != null) atmosphere.SetFloat(MotionTime, elapsed);
        if (smoke != null) smoke.SetElapsed(elapsed);
        if (forestFog != null) forestFog.SetElapsed(elapsed);
        if (headbandRibbons != null) headbandRibbons.SetElapsed(elapsed);
        if (beam != null)
        {
            float angle = 0.64f + Mathf.Sin(elapsed * 0.82f) * 0.22f;
            beam.SetAim(angle);
            wallLight.SetAim(angle);
            float upperLeftAngle = 2.48f + Mathf.Sin(elapsed * 0.82f + 1.8f) * 0.25f;
            upperLeftBeam.SetAim(upperLeftAngle);
            upperLeftWallLight.SetAim(upperLeftAngle);
        }
    }

    private void OnDisable()
    {
        transform.localScale = originalScale;
        if (reflectorRoot != null) reflectorRoot.gameObject.SetActive(false);
        if (smoke != null) smoke.gameObject.SetActive(false);
        if (forestFog != null) forestFog.gameObject.SetActive(false);
        if (headbandRibbons != null) headbandRibbons.gameObject.SetActive(false);
        if (background != null) background.sprite = originalBackgroundSprite;
        if (atmosphere == null) return;

        background.material = previousMaterial;
        Destroy(atmosphere);
        atmosphere = null;
    }

    private void CreateReflector()
    {
        if (reflectorRoot != null)
        {
            reflectorRoot.gameObject.SetActive(true);
            return;
        }

        reflectorRoot = CreateFullSizeRect("Reflectores del menu", transform);
        RectTransform right = CreateFullSizeRect("Reflector derecho", reflectorRoot);
        beam = CreateLayer("Haz del reflector derecho", MenuReflectorLayer.Layer.Beam, right);
        CreateLayer("Muro delante del haz", MenuReflectorLayer.Layer.Wall, right);
        wallLight = CreateLayer("Luz sobre el muro", MenuReflectorLayer.Layer.WallLight, right);
        CreateLayer("Robot delante del haz", MenuReflectorLayer.Layer.Robot, right);

        RectTransform upperLeft = CreateFullSizeRect("Reflector superior izquierdo", reflectorRoot);
        upperLeftBeam = CreateLayer("Haz superior izquierdo", MenuReflectorLayer.Layer.Beam, upperLeft, true);
        CreateLayer("Torre delante del haz", MenuReflectorLayer.Layer.Wall, upperLeft, true);
        upperLeftWallLight = CreateLayer("Luz sobre la torre", MenuReflectorLayer.Layer.WallLight, upperLeft, true);
        CreateLayer("Robot inferior delante del haz", MenuReflectorLayer.Layer.Robot, upperLeft, true);
    }

    private MenuReflectorLayer CreateLayer(string layerName, MenuReflectorLayer.Layer kind,
        RectTransform reflector, bool upperLeft = false)
    {
        RectTransform layerRect = CreateFullSizeRect(layerName, reflector);
        MenuReflectorLayer layer = layerRect.gameObject.AddComponent<MenuReflectorLayer>();
        layer.Configure(kind, background.sprite.texture, upperLeft);
        return layer;
    }

    private static RectTransform CreateFullSizeRect(string objectName, Transform parent)
    {
        GameObject layerObject = new GameObject(objectName, typeof(RectTransform));
        RectTransform layerRect = (RectTransform)layerObject.transform;
        layerRect.SetParent(parent, false);
        layerRect.anchorMax = Vector2.one;
        layerRect.anchorMin = Vector2.zero;
        layerRect.offsetMin = Vector2.zero;
        layerRect.offsetMax = Vector2.zero;
        return layerRect;
    }
}
