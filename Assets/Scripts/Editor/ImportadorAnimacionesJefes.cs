using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Herramientas > Jefes > Importar animaciones
//
// Toma las hojas de sprites de los jefes 2 a 5 (PNG de 1280x1280, 5x5 cuadros de 256x256) que estén en
// Assets/Arte/Enemigos/JefeN/ con el nombre de Assets/peticiones/AnimacionesJefes_Prompts.txt
// (por ejemplo Dron_Rafaga.png), las corta, arma los clips y el Animator Controller del jefe y se los
// pone a su prefab. Se puede correr las veces que haga falta: cuando llegue una hoja nueva, se copia a
// la carpeta del jefe y se vuelve a correr.
//
// Para que no "salte" al cambiar de animación, cada hoja se ancla a los pies del personaje (al centro
// de las hélices en el dron) y se escala para que mida lo mismo que la imagen de referencia del jefe.
public static class ImportadorAnimacionesJefes
{
    private const int Lado = 256;          // tamaño de cada cuadro
    private const int Columnas = 5;
    private const int Cuadros = 25;
    private const float Fps = 12f;          // igual que el Jefe 1

    private class Clip
    {
        public string nombre;               // nombre del estado ("Vuelo")
        public string[] hojas;              // la primera que exista
        public int desde, hasta;            // cuadros (0..24)
        public bool loop, idaVuelta;
        public Clip(string nombre, bool loop, int desde = 0, int hasta = Cuadros - 1, bool idaVuelta = false, params string[] hojas)
        {
            this.nombre = nombre; this.loop = loop; this.desde = desde; this.hasta = hasta; this.idaVuelta = idaVuelta;
            this.hojas = hojas.Length > 0 ? hojas : new[] { nombre };
        }
    }

    private class Jefe
    {
        public string carpeta, prefijo, prefab, referencia, hojaBase;
        public bool volador;                                  // se ancla arriba y se mide a lo ancho
        public Dictionary<string, float> escalas = new Dictionary<string, float>();   // ajuste por hoja
        public List<Clip> clips = new List<Clip>();
        public string Ruta(string hoja) => $"{carpeta}/{prefijo}_{hoja}.png";
        public float Escala(string hoja) => escalas.TryGetValue(hoja, out float e) ? e : 1f;
    }

    private static List<Jefe> Jefes()
    {
        var j2 = new Jefe
        {
            carpeta = "Assets/Arte/Enemigos/Jefe2", prefijo = "Dron", hojaBase = "Vuelo", volador = true,
            prefab = "Assets/Prefabs/Enemigos/Jefe2_DronVolador.prefab",
            referencia = "Assets/Arte/Niveles/Nivel2/boss_ref_dron_volador_reforzado.png",
            escalas = { ["Vuelo"] = 1.1f, ["AvisoPicada"] = 0.8f },
            clips =
            {
                new Clip("Vuelo", true), new Clip("AvisoRafaga", false), new Clip("Rafaga", true),
                new Clip("AvisoPicada", false), new Clip("Picada", true), new Clip("Recalentado", true),
                new Clip("Llamado", false), new Clip("Alarma", false), new Clip("Muerte", false),
            },
        };
        var j3 = new Jefe
        {
            carpeta = "Assets/Arte/Enemigos/Jefe3", prefijo = "Lanzallamas", hojaBase = "Idle",
            prefab = "Assets/Prefabs/Enemigos/Jefe3_RobotLanzallamas.prefab",
            referencia = "Assets/Arte/Niveles/Nivel3/boss_ref_robot_lanzallamas.png",
            escalas = { ["AvisoEmbestida"] = 1.15f, ["LanzarBolas"] = 1.1f, ["Muerte"] = 1.12f },
            clips =
            {
                // La hoja de Idle echa fuego casi todo el tiempo: solo se usan los últimos cuadros, de ida y vuelta
                new Clip("Idle", true, 19, 24, true),
                new Clip("Caminar", true), new Clip("AvisoLlamarada", false), new Clip("Llamarada", true),
                new Clip("Recalentado", true), new Clip("LanzarBolas", false), new Clip("AvisoEmbestida", false),
                new Clip("Embestida", true), new Clip("Aturdido", true), new Clip("Alarma", false), new Clip("Muerte", false),
            },
        };
        var j4 = new Jefe
        {
            carpeta = "Assets/Arte/Enemigos/Jefe4", prefijo = "Destructor", hojaBase = "Idle",
            prefab = "Assets/Prefabs/Enemigos/Jefe4_Destructor.prefab",
            referencia = "Assets/Arte/Niveles/Nivel4/boss_destructor_cuerpo.png",
            escalas = { ["Idle"] = 0.85f, ["Caminar"] = 0.92f, ["Barrido"] = 0.95f, ["LanzarBolazo"] = 1.05f,
                        ["Pisoton"] = 1.1f, ["Alarma"] = 0.9f, ["Muerte"] = 0.9f },
            clips =
            {
                new Clip("Idle", true), new Clip("Caminar", true),
                // Si llega la hoja AvisoBolazo se usa esa; mientras, la preparación de LanzarBolazo (cuadros 0-8)
                new Clip("AvisoBolazo", false, 0, 8, false, "AvisoBolazo", "LanzarBolazo"),
                new Clip("LanzarBolazo", false, 9, 24),
                new Clip("JalarCadena", true), new Clip("Barrido", true),
                // El pisotón se parte en tres: agacharse (aviso), en el aire y la caída
                new Clip("AvisoPisoton", false, 0, 8, false, "Pisoton"),
                new Clip("SaltoPisoton", false, 9, 14, false, "Pisoton"),
                new Clip("CaidaPisoton", false, 15, 24, false, "Pisoton"),
                new Clip("Alarma", false), new Clip("Muerte", false),
            },
        };
        var j5 = new Jefe
        {
            carpeta = "Assets/Arte/Enemigos/Jefe5", prefijo = "ADO342", hojaBase = "Idle",
            prefab = "Assets/Prefabs/Enemigos/Jefe5_ADO342.prefab",
            referencia = "Assets/Arte/Niveles/Nivel5/boss_ado342_seated_throne.png",
            clips = { new Clip("Idle", true), new Clip("Alarma", false), new Clip("Expuesto", true), new Clip("Muerte", false) },
        };
        return new List<Jefe> { j2, j3, j4, j5 };
    }

    // Las hojas que llegaron en Assets/AnimacionesFaltantes con otros nombres
    private static readonly (string origen, string destino)[] Mover =
    {
        ("Jefe 2/DronJefe-dron_vuelo", "Jefe2/Dron_Vuelo"),
        ("Jefe 2/DronJefe-dron_avisorafaga", "Jefe2/Dron_AvisoRafaga"),
        ("Jefe 2/DronJefe-dron_rafaga", "Jefe2/Dron_Rafaga"),
        ("Jefe 2/DronJefe-dron_avisopicada", "Jefe2/Dron_AvisoPicada"),
        ("Jefe 2/DronJefe-dron_picada", "Jefe2/Dron_Picada"),
        ("Jefe 2/DronJefe-dron_recalentado", "Jefe2/Dron_Recalentado"),
        ("Jefe 2/DronJefe-dron_llamado", "Jefe2/Dron_Llamado"),
        ("Jefe 2/DronJefe-dron_alarma", "Jefe2/Dron_Alarma"),
        ("Jefe 2/DronJefe-dron_muerte", "Jefe2/Dron_Muerte"),
        ("Jefe 3/jefe 3-lanzallamas_idle", "Jefe3/Lanzallamas_Idle"),
        ("Jefe 3/jefe 3-lanzallamas_caminar", "Jefe3/Lanzallamas_Caminar"),
        ("Jefe 3/jefe 3-lanzallamas_avisollamarada", "Jefe3/Lanzallamas_AvisoLlamarada"),
        ("Jefe 3/jefe 3-lanzallamas_llamarada", "Jefe3/Lanzallamas_Llamarada"),
        ("Jefe 3/jefe 3-lanzallamas_recalentado", "Jefe3/Lanzallamas_Recalentado"),
        ("Jefe 3/jefe 3-lanzallamas_lanzarbolas", "Jefe3/Lanzallamas_LanzarBolas"),
        ("Jefe 3/jefe 3-lanzallamas_avisoembestida", "Jefe3/Lanzallamas_AvisoEmbestida"),
        ("Jefe 3/jefe 3-lanzallamas_embestida", "Jefe3/Lanzallamas_Embestida"),
        ("Jefe 3/jefe 3-lanzallamas_muerte-v1", "Jefe3/Lanzallamas_Muerte"),
        ("Jefe 4/Jefe4-destructor_idle", "Jefe4/Destructor_Idle"),
        ("Jefe 4/Jefe4-destructor_caminar", "Jefe4/Destructor_Caminar"),
        ("Jefe 4/Jefe4-destructor_lanzarbolazo", "Jefe4/Destructor_LanzarBolazo"),
        ("Jefe 4/Jefe4-destructor_barrido", "Jefe4/Destructor_Barrido"),
        ("Jefe 4/Jefe4-destructor_pisoton", "Jefe4/Destructor_Pisoton"),
        ("Jefe 4/Jefe4-destructor_alarma", "Jefe4/Destructor_Alarma"),
        ("Jefe 4/Jefe4-destructor_muerte", "Jefe4/Destructor_Muerte"),
    };

    [MenuItem("Herramientas/Jefes/Importar animaciones")]
    public static void Importar()
    {
        MoverHojasNuevas();
        var resumen = new List<string>();
        foreach (Jefe j in Jefes()) resumen.Add(ImportarJefe(j));
        AssetDatabase.SaveAssets();
        Debug.Log("Animaciones de jefes:\n" + string.Join("\n", resumen));
    }

    private static void MoverHojasNuevas()
    {
        foreach (var (origen, destino) in Mover)
        {
            string de = $"Assets/AnimacionesFaltantes/{origen}.png";
            string a = $"Assets/Arte/Enemigos/{destino}.png";
            if (!File.Exists(de) || File.Exists(a)) continue;
            CrearCarpeta(Path.GetDirectoryName(a).Replace('\\', '/'));
            string error = AssetDatabase.MoveAsset(de, a);
            if (!string.IsNullOrEmpty(error)) Debug.LogError($"No se pudo mover {de}: {error}");
        }
    }

    private static string ImportarJefe(Jefe j)
    {
        if (!File.Exists(j.Ruta(j.hojaBase))) return $"{j.prefijo}: sin hojas (falta {j.prefijo}_{j.hojaBase}.png)";

        // Píxeles por unidad: la hoja base, a su escala, mide lo mismo que la imagen de referencia
        float ppuBase = 100f;
        var refImp = AssetImporter.GetAtPath(j.referencia) as TextureImporter;
        var medidaBase = Medir(j.Ruta(j.hojaBase), j.volador);
        float medidaRef = MedirReferencia(j.referencia, j.volador);
        if (refImp != null && medidaRef > 0f)
            ppuBase = medidaBase.medida * j.Escala(j.hojaBase) / (medidaRef / refImp.spritePixelsPerUnit);

        // Cortar las hojas que existan
        var hojas = new HashSet<string>(j.clips.SelectMany(c => c.hojas).Where(h => File.Exists(j.Ruta(h))));
        foreach (string h in hojas) CortarHoja(j.Ruta(h), j.volador, ppuBase / j.Escala(h));

        // Clips
        string carpetaClips = j.carpeta + "/Animaciones";
        CrearCarpeta(carpetaClips);
        var hechos = new List<AnimationClip>();
        var faltan = new List<string>();
        foreach (Clip c in j.clips)
        {
            string hoja = c.hojas.FirstOrDefault(h => hojas.Contains(h));
            if (hoja == null) { faltan.Add(c.nombre); continue; }
            // Si la hoja es la propia del clip, se usa completa
            bool propia = hoja == c.nombre;
            int desde = propia && c.hojas.Length > 1 ? 0 : c.desde;
            int hasta = propia && c.hojas.Length > 1 ? Cuadros - 1 : c.hasta;
            hechos.Add(CrearClip($"{carpetaClips}/{j.prefijo}_{c.nombre}.anim", j.Ruta(hoja), desde, hasta, c.loop, c.idaVuelta));
        }

        var controller = CrearController($"{j.carpeta}/{Path.GetFileNameWithoutExtension(j.prefab)}.controller", hechos);
        AsignarAPrefab(j, controller, hechos[0]);
        return $"{j.prefijo}: {hechos.Count} animaciones (PPU base {ppuBase:0.0})" +
               (faltan.Count > 0 ? $"; faltan: {string.Join(", ", faltan)}" : "");
    }

    // ---------------------------------------------------------------- Medir y cortar

    private static Color32[] LeerPng(string ruta, out int ancho, out int alto)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(ruta));
        ancho = tex.width; alto = tex.height;
        var px = tex.GetPixels32();
        Object.DestroyImmediate(tex);
        return px;
    }

    // Cuadro i (0 arriba a la izquierda) en coordenadas de la textura (origen abajo a la izquierda)
    private static RectInt Celda(int i, int altoTex) =>
        new RectInt((i % Columnas) * Lado, altoTex - (i / Columnas + 1) * Lado, Lado, Lado);

    // Caja del personaje en un cuadro, medida desde ARRIBA del cuadro (como en la imagen)
    private static bool Caja(Color32[] px, int ancho, RectInt r, out int izq, out int der, out int arriba, out int abajo)
    {
        izq = int.MaxValue; der = -1; arriba = int.MaxValue; abajo = -1;
        for (int y = 0; y < r.height; y++)
            for (int x = 0; x < r.width; x++)
            {
                if (px[(r.y + y) * ancho + r.x + x].a <= 40) continue;
                int yArriba = r.height - 1 - y;
                if (x < izq) izq = x;
                if (x > der) der = x;
                if (yArriba < arriba) arriba = yArriba;
                if (yArriba > abajo) abajo = yArriba;
            }
        return der >= 0;
    }

    private static float Mediana(List<float> v)
    {
        if (v.Count == 0) return 0f;
        v.Sort();
        return v[v.Count / 2];
    }

    // Punto de anclaje (en píxeles desde arriba-izquierda del cuadro) y medida del personaje en el cuadro 0
    private static (Vector2 ancla, float medida) Medir(string ruta, bool volador)
    {
        var px = LeerPng(ruta, out int ancho, out int alto);
        var cajas = new List<(int izq, int der, int arriba, int abajo)>();
        for (int i = 0; i < Cuadros; i++)
            if (Caja(px, ancho, Celda(i, alto), out int iz, out int de, out int ar, out int ab)) cajas.Add((iz, de, ar, ab));
            else cajas.Add((0, 0, 0, 0));
        var c0 = cajas[0];

        if (volador)
        {
            // Dron: centro de las hélices (franja de arriba) y un poco abajo del borde superior
            var xs = new List<float>(); var tops = new List<float>();
            for (int i = 0; i < Cuadros; i++)
            {
                var r = Celda(i, alto);
                int top = cajas[i].arriba;
                int mn = int.MaxValue, mx = -1;
                for (int y = top; y < Mathf.Min(top + 25, Lado); y++)
                    for (int x = 0; x < Lado; x++)
                        if (px[(r.y + Lado - 1 - y) * ancho + r.x + x].a > 40) { mn = Mathf.Min(mn, x); mx = Mathf.Max(mx, x); }
                if (mx >= 0) xs.Add((mn + mx) * 0.5f);
                tops.Add(top);
            }
            return (new Vector2(Mediana(xs), Mediana(tops) + 50f), c0.der - c0.izq + 1);
        }

        // Personaje de pie: el piso es la línea más baja habitual; x = centro de los pies
        var bajos = cajas.Select(c => (float)c.abajo + 1).ToList();
        float piso = Mediana(new List<float>(bajos));
        var centros = new List<float>();
        for (int i = 0; i < Cuadros; i++)
        {
            if (Mathf.Abs(bajos[i] - piso) > 3f) continue;
            var r = Celda(i, alto);
            int mn = int.MaxValue, mx = -1;
            for (int y = (int)piso - 14; y < (int)piso; y++)
                for (int x = 0; x < Lado; x++)
                    if (px[(r.y + Lado - 1 - y) * ancho + r.x + x].a > 40) { mn = Mathf.Min(mn, x); mx = Mathf.Max(mx, x); }
            if (mx >= 0) centros.Add((mn + mx) * 0.5f);
        }
        return (new Vector2(Mediana(centros), piso), c0.abajo - c0.arriba + 1);
    }

    private static float MedirReferencia(string ruta, bool volador)
    {
        if (!File.Exists(ruta)) return 0f;
        var px = LeerPng(ruta, out int ancho, out int alto);
        if (!Caja(px, ancho, new RectInt(0, 0, ancho, alto), out int iz, out int de, out int ar, out int ab)) return 0f;
        return volador ? de - iz + 1 : ab - ar + 1;
    }

    private static void CortarHoja(string ruta, bool volador, float ppu)
    {
        var (ancla, _) = Medir(ruta, volador);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.filterMode = FilterMode.Point;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = 2048;
        imp.spritePixelsPerUnit = ppu;

        var fabrica = new SpriteDataProviderFactories();
        fabrica.Init();
        var datos = fabrica.GetSpriteEditorDataProviderFromObject(imp);
        datos.InitSpriteEditorDataProvider();
        // Reusar los IDs de una importación anterior para no romper los clips
        var previos = datos.GetSpriteRects().ToDictionary(s => s.name, s => s.spriteID);
        string baseNombre = Path.GetFileNameWithoutExtension(ruta);
        var pivote = new Vector2(ancla.x / Lado, 1f - ancla.y / Lado);
        var rects = new List<SpriteRect>();
        for (int i = 0; i < Cuadros; i++)
        {
            string n = $"{baseNombre}_{i:00}";
            var cel = Celda(i, Columnas * Lado);
            rects.Add(new SpriteRect
            {
                name = n,
                rect = new Rect(cel.x, cel.y, Lado, Lado),
                alignment = SpriteAlignment.Custom,
                pivot = pivote,
                spriteID = previos.TryGetValue(n, out GUID id) ? id : GUID.Generate(),
            });
        }
        datos.SetSpriteRects(rects.ToArray());
        var nombres = datos.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nombres?.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        datos.Apply();
        imp.SaveAndReimport();
    }

    // ---------------------------------------------------------------- Clips y controller

    private static Sprite[] Sprites(string ruta) =>
        AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().OrderBy(s => s.name).ToArray();

    private static AnimationClip CrearClip(string ruta, string hoja, int desde, int hasta, bool loop, bool idaVuelta)
    {
        Sprite[] s = Sprites(hoja);
        var orden = new List<Sprite>();
        for (int i = desde; i <= hasta && i < s.Length; i++) orden.Add(s[i]);
        if (idaVuelta) for (int i = hasta - 1; i > desde; i--) orden.Add(s[i]);

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
        bool nuevo = clip == null;
        if (nuevo) clip = new AnimationClip();
        clip.ClearCurves();
        clip.frameRate = Fps;
        var enlace = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var claves = new ObjectReferenceKeyframe[orden.Count + 1];
        for (int i = 0; i < orden.Count; i++) claves[i] = new ObjectReferenceKeyframe { time = i / Fps, value = orden[i] };
        // Clave final para que el último cuadro dure lo mismo que los demás
        claves[orden.Count] = new ObjectReferenceKeyframe { time = orden.Count / Fps, value = orden[orden.Count - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, enlace, claves);
        var ajustes = AnimationUtility.GetAnimationClipSettings(clip);
        ajustes.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, ajustes);
        if (nuevo) AssetDatabase.CreateAsset(clip, ruta);
        else EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CrearController(string ruta, List<AnimationClip> clips)
    {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(ruta);
        var sm = ctrl.layers[0].stateMachine;
        foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);
        for (int i = 0; i < clips.Count; i++)
        {
            string nombre = clips[i].name.Substring(clips[i].name.IndexOf('_') + 1);
            var st = sm.AddState(nombre, new Vector3(300f + (i % 3) * 220f, i / 3 * 70f, 0f));
            st.motion = clips[i];
            st.writeDefaultValues = false;
        }
        sm.defaultState = sm.states[0].state;
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    private static void AsignarAPrefab(Jefe j, AnimatorController ctrl, AnimationClip primero)
    {
        GameObject raiz = PrefabUtility.LoadPrefabContents(j.prefab);
        try
        {
            Transform visual = raiz.transform.Find("Visual");
            if (visual == null) { Debug.LogError($"{j.prefab} no tiene hijo Visual"); return; }
            // (sin '??': los componentes de Unity no son null de verdad cuando faltan)
            var anim = visual.GetComponent<Animator>();
            if (anim == null) anim = visual.gameObject.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var animador = visual.GetComponent<JefeAnimador>();
            if (animador == null) animador = visual.gameObject.AddComponent<JefeAnimador>();

            // Primer cuadro de la animación base para que se vea bien en el editor
            var sr = visual.GetComponent<SpriteRenderer>();
            var claves = AnimationUtility.GetObjectReferenceCurve(primero, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
            if (sr != null && claves != null && claves.Length > 0) sr.sprite = (Sprite)claves[0].value;

            var jefe = raiz.GetComponent<JefeBase>();
            if (jefe != null)
            {
                var so = new SerializedObject(jefe);
                var p = so.FindProperty("animador");
                if (p != null) { p.objectReferenceValue = animador; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
            PrefabUtility.SaveAsPrefabAsset(raiz, j.prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(raiz); }
    }

    private static void CrearCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        CrearCarpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }
}
