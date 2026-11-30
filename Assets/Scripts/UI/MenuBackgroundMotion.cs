using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class MenuBackgroundMotion : MonoBehaviour
{
    [SerializeField] private Shader atmosphereShader;
    [SerializeField] private bool reduceMotion;

    private static readonly int MotionTime = Shader.PropertyToID("_MotionTime");
    private Image background;
    private Material previousMaterial;
    private Material atmosphere;
    private RectTransform reflectorRoot;
    private MenuReflectorLayer beam;
    private MenuReflectorLayer wallLight;
    private Vector3 originalScale;
    private float openedAt;

    private void OnEnable()
    {
        background = GetComponent<Image>();
        originalScale = transform.localScale;
        openedAt = Time.unscaledTime;

        if (reduceMotion || atmosphereShader == null || !atmosphereShader.isSupported) return;

        previousMaterial = background.material;
        atmosphere = new Material(atmosphereShader) { hideFlags = HideFlags.HideAndDontSave };
        background.material = atmosphere;
        CreateReflector();
    }

    private void Update()
    {
        if (reduceMotion) return;

        float elapsed = Time.unscaledTime - openedAt;
        float remaining = 1f - Mathf.Clamp01(elapsed / 1.2f);
        transform.localScale = originalScale * (1f + 0.03f * (1f - remaining * remaining * remaining));
        if (atmosphere != null) atmosphere.SetFloat(MotionTime, elapsed);
        if (beam != null)
        {
            float angle = 0.64f + Mathf.Sin(elapsed * 0.82f) * 0.22f;
            beam.SetAim(angle);
            wallLight.SetAim(angle);
        }
    }

    private void OnDisable()
    {
        transform.localScale = originalScale;
        if (reflectorRoot != null) reflectorRoot.gameObject.SetActive(false);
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

        reflectorRoot = CreateFullSizeRect("Reflector derecho", transform);
        beam = CreateLayer("Haz del reflector derecho", MenuReflectorLayer.Layer.Beam);
        CreateLayer("Muro delante del haz", MenuReflectorLayer.Layer.Wall);
        wallLight = CreateLayer("Luz sobre el muro", MenuReflectorLayer.Layer.WallLight);
        CreateLayer("Robot delante del haz", MenuReflectorLayer.Layer.Robot);
    }

    private MenuReflectorLayer CreateLayer(string layerName, MenuReflectorLayer.Layer kind)
    {
        RectTransform layerRect = CreateFullSizeRect(layerName, reflectorRoot);
        MenuReflectorLayer layer = layerRect.gameObject.AddComponent<MenuReflectorLayer>();
        layer.Configure(kind, background.sprite.texture);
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
