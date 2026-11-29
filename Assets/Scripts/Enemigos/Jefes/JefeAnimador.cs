using System.Collections.Generic;
using UnityEngine;

// Reproduce las animaciones de un jefe por nombre ("Idle", "Caminar", "Muerte"...).
// Va en el mismo objeto que el SpriteRenderer (el hijo "Visual") junto a su Animator.
// Los estados del Animator Controller se llaman igual que la parte final del clip
// (clip "Dron_Vuelo" -> estado "Vuelo"); los arma Herramientas > Jefes > Importar animaciones.
// Si una animación todavía no existe, Reproducir no hace nada y el jefe se queda con la que
// tenía: el código del jefe sigue dando temblor e inclinación como respaldo.
[RequireComponent(typeof(Animator))]
public class JefeAnimador : MonoBehaviour
{
    private Animator animator;
    private readonly Dictionary<string, float> duraciones = new Dictionary<string, float>();
    private string actual;

    public bool TieneAnimaciones { get { Preparar(); return duraciones.Count > 0; } }
    public string Actual => actual;

    private void Awake() => Preparar();

    private void Preparar()
    {
        if (animator != null) return;
        animator = GetComponent<Animator>();
        duraciones.Clear();
        if (animator == null || animator.runtimeAnimatorController == null) return;
        foreach (AnimationClip c in animator.runtimeAnimatorController.animationClips)
        {
            string n = c.name;
            int i = n.IndexOf('_');
            if (i >= 0) n = n.Substring(i + 1);
            duraciones[n] = c.length;
        }
    }

    public bool Tiene(string nombre)
    {
        Preparar();
        return duraciones.ContainsKey(nombre);
    }

    public float Duracion(string nombre) => Tiene(nombre) ? duraciones[nombre] : 0f;

    // duracion > 0: ajusta la velocidad para que la animación dure eso (avisos sincronizados con el código).
    // Si ya se está reproduciendo, solo ajusta la velocidad, salvo que se pida reiniciar.
    // Devuelve false si la animación no existe.
    public bool Reproducir(string nombre, float duracion = 0f, bool reiniciar = false)
    {
        if (!Tiene(nombre)) return false;
        animator.speed = duracion > 0f ? duraciones[nombre] / duracion : 1f;
        if (nombre == actual && !reiniciar) return true;
        actual = nombre;
        animator.Play(nombre, 0, 0f);
        return true;
    }

    // Reproduce la primera que exista de la lista (para sustituir las que faltan por otra parecida)
    public bool ReproducirPrimera(float duracion, params string[] nombres)
    {
        foreach (string n in nombres)
            if (Reproducir(n, duracion)) return true;
        return false;
    }
}
