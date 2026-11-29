using UnityEngine;

// Datos del personaje que muestra el HUD: nombre, marco de color y retratos según el daño.
// Va en el prefab de cada personaje jugable.
public class PerfilHUD : MonoBehaviour
{
    [SerializeField] private string nombre = "JUGADOR";
    [Tooltip("Marco hexagonal del color del personaje")]
    [SerializeField] private Sprite marco;
    [Tooltip("Retratos de menos a más golpeado. Se elige uno según los corazones que le quedan")]
    [SerializeField] private Sprite[] retratosDanio;

    public string Nombre => nombre;
    public Sprite Marco => marco;
    public Sprite[] RetratosDanio => retratosDanio;
}
