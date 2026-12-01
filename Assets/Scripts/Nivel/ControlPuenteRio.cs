using System.Collections;
using UnityEngine;

// El control de la caseta se activa una sola vez al entrar el jugador.
public class ControlPuenteRio : MonoBehaviour
{
    [SerializeField] private Transform bisagra;
    [SerializeField] private BoxCollider2D tablero;
    [SerializeField] private GameObject puertaSalida;
    [SerializeField] private SpriteRenderer piloto;

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (!otro.CompareTag("Player")) return;
        GetComponent<Collider2D>().enabled = false;
        StartCoroutine(BajarPuente());
    }

    private IEnumerator BajarPuente()
    {
        piloto.color = new Color32(112, 221, 172, 255);
        Quaternion inicio = bisagra.localRotation;
        const float duracion = 1.2f;
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            bisagra.localRotation = Quaternion.Slerp(inicio, Quaternion.identity,
                Mathf.SmoothStep(0f, 1f, t / duracion));
            yield return null;
        }
        bisagra.localRotation = Quaternion.identity;
        tablero.enabled = true;
        puertaSalida.SetActive(false);
    }
}
