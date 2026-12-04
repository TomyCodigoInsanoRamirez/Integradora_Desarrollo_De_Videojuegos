using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class AguaNadable : MonoBehaviour
{
    [SerializeField] private AudioClip splashSound;
    private BoxCollider2D volumen;
    public float Superficie => volumen.bounds.max.y;

    private void Awake()
    {
        volumen = GetComponent<BoxCollider2D>();
        volumen.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (otro.CompareTag("Player")) SoundFX.Play(splashSound);
    }
}