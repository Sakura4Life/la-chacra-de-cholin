using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// El solar donde estaba el heno y el sitio de los edificios que se compran en la tienda. Va en el objeto Heno.
// - Hace el heno tocable: al terminar la misión del pollito, Cholin pide retirarlo.
// - Al retirarlo quedan disponibles los edificios de la tienda: el criadero de cuy, la ampliación de granja
//   y los corrales grandes (estos piden haber comprado la ampliación, porque van sobre el terreno nuevo).
// - El espantapájaros (junto a las parcelas) y el silo (al lado del granero, sobre el terreno nuevo) son adornos.
// Cada edificio es un contenedor apagado en el prefab que se enciende (con rebote) al comprarlo. Los contenedores
// Espantapajaros y Silo están vacíos: su modelo se crea al colocarlos, con el tamaño pedido, y se aparta solo
// de los edificios, las parcelas y los corrales (también de los corrales que aún no se compran).
// Al añadirlo en el Inspector busca solos los objetos CriaderoCuy, Ampliacion, CorralCerdo, CorralLlama, CorralVaca,
// Espantapajaros y Silo (menú ⋮ → Reset).
public class SolarEdificios : MonoBehaviour
{
    public static SolarEdificios Instance { get; private set; }

    static readonly Edificio[] todos = (Edificio[])System.Enum.GetValues(typeof(Edificio));

    [Tooltip("El contenedor del criadero de cuy, apagado en el prefab. Se enciende al comprarlo.")]
    [SerializeField] GameObject criaderoCuy;
    [Tooltip("El contenedor del terreno nuevo junto al granero, apagado en el prefab. Se enciende al comprar la ampliación. " +
             "Su pivote debe estar en el centro del terreno nuevo (así crece desde el centro).")]
    [SerializeField] GameObject ampliacion;
    [Tooltip("El corral de cerdos (cuatro vallas + el componente Corral), apagado en el prefab. Se enciende al comprarlo, " +
             "y para comprarlo hay que tener la ampliación. Colócalo sobre el terreno nuevo.")]
    [SerializeField] GameObject corralCerdo;
    [Tooltip("El corral de llamas (cuatro vallas + el componente Corral), apagado en el prefab. Igual que el de cerdos: " +
             "hay que tener la ampliación y va sobre el terreno nuevo, en otro sitio que el de los cerdos.")]
    [SerializeField] GameObject corralLlama;
    [Tooltip("El corral de vacas (cuatro vallas + el componente Corral), apagado en el prefab. Igual que los otros corrales grandes: " +
             "hay que tener la ampliación y va sobre el terreno nuevo, en otro sitio que los demás.")]
    [SerializeField] GameObject corralVaca;

    [Header("Adornos")]
    [Tooltip("Contenedor vacío junto a las parcelas, apagado en el prefab. Su posición es el centro del espantapájaros.")]
    [SerializeField] GameObject espantapajaros;
    [Tooltip("Contenedor vacío al lado del granero, sobre el terreno nuevo, apagado en el prefab. Su posición es el centro del silo.")]
    [SerializeField] GameObject silo;
    [SerializeField] GameObject modeloEspantapajaros;
    [SerializeField] GameObject modeloSilo;
    [Tooltip("Alto del espantapájaros en unidades de granja (la granja mide 1,1 de lado).")]
    [SerializeField] float altoEspantapajaros = 0.11f;
    [Tooltip("Alto del silo en unidades de granja.")]
    [SerializeField] float altoSilo = 0.26f;
    [Tooltip("Separación mínima con edificios, parcelas, corrales y el borde de la granja.")]
    [SerializeField] float separacion = 0.012f;

    bool henoOculto;
    readonly HashSet<Edificio> colocados = new HashSet<Edificio>();
    Collider colisionHeno;

    void Reset()
    {
        var raiz = transform.root;
        var t = raiz.Find("CriaderoCuy");
        if (t != null) criaderoCuy = t.gameObject;
        t = raiz.Find("Ampliacion");
        if (t != null) ampliacion = t.gameObject;
        t = raiz.Find("CorralCerdo");
        if (t != null) corralCerdo = t.gameObject;
        t = raiz.Find("CorralLlama");
        if (t != null) corralLlama = t.gameObject;
        t = raiz.Find("CorralVaca");
        if (t != null) corralVaca = t.gameObject;
        t = raiz.Find("Espantapajaros");
        if (t != null) espantapajaros = t.gameObject;
        t = raiz.Find("Silo");
        if (t != null) silo = t.gameObject;
#if UNITY_EDITOR
        modeloEspantapajaros = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(RutaEspantapajaros);
        modeloSilo = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(RutaSilo);
#endif
    }

#if UNITY_EDITOR
    const string RutaEspantapajaros = "Assets/_Project/Modelos/Escenario/espantaPajaros.glb";
    const string RutaSilo = "Assets/_Project/Modelos/Edificios/silo.glb";

    // Para revisar en el Editor dónde queda un adorno sin entrar en Play.
    public void ProbarColocacion(Edificio e) { Colocar(e, false); }

    // Si falta algún adorno o su modelo (por ejemplo, tras añadir el script), se asigna solo en el Editor.
    void OnValidate()
    {
        if (espantapajaros == null || silo == null)
        {
            var raiz = transform.parent != null ? transform.parent : transform;
            if (espantapajaros == null) { var t = raiz.Find("Espantapajaros"); if (t != null) espantapajaros = t.gameObject; }
            if (silo == null) { var t = raiz.Find("Silo"); if (t != null) silo = t.gameObject; }
        }
        if (modeloEspantapajaros == null) modeloEspantapajaros = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(RutaEspantapajaros);
        if (modeloSilo == null) modeloSilo = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(RutaSilo);
    }
#endif

    GameObject Contenedor(Edificio e)
    {
        switch (e)
        {
            case Edificio.Ampliacion: return ampliacion;
            case Edificio.CorralCerdo: return corralCerdo;
            case Edificio.CorralLlama: return corralLlama;
            case Edificio.CorralVaca: return corralVaca;
            case Edificio.Espantapajaros: return espantapajaros;
            case Edificio.Silo: return silo;
            default: return criaderoCuy;
        }
    }

    void Awake()
    {
        Instance = this;

        // Los contenedores de los adornos son hermanos del heno: si no quedaron asignados, se buscan por su nombre.
        var padre = transform.parent;
        if (padre != null)
        {
            if (espantapajaros == null) { var t = padre.Find("Espantapajaros"); if (t != null) espantapajaros = t.gameObject; }
            if (silo == null) { var t = padre.Find("Silo"); if (t != null) silo = t.gameObject; }
        }

        foreach (var e in todos)
        {
            var c = Contenedor(e);
            if (c != null) c.SetActive(false);
        }

        // El heno se toca y brilla cuando Cholin pide retirarlo.
        if (GetComponent<Resaltado>() == null) gameObject.AddComponent<Resaltado>();
        ModeloUtil.AsegurarCollider(gameObject);
        colisionHeno = GetComponentInChildren<Collider>();
        if (GetComponent<Interactuable>() == null) Interactuable.Crear(gameObject, Interactuable.Tipo.Heno);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    void Update()
    {
        var mision = MisionController.Instance;
        var juego = EstadoJuego.Instance;

        if (!henoOculto && mision != null && mision.SolarLibre) OcultarHeno();

        // Edificios comprados (también al cargar una partida): se colocan sin animación.
        if (juego == null) return;
        foreach (var e in todos)
            if (!colocados.Contains(e) && juego.TieneEdificio(e)) Colocar(e, false);
    }

    void OcultarHeno()
    {
        henoOculto = true;
        foreach (Transform hijo in transform) hijo.gameObject.SetActive(false);
        if (colisionHeno != null) colisionHeno.enabled = false;
        var interactuable = GetComponent<Interactuable>();
        if (interactuable != null) interactuable.Resaltar(false);
    }

    // ¿Se puede comprar ahora este edificio? Si no, 'motivo' dice por qué (lo usa la tienda).
    public static bool Disponible(Edificio e, out string motivo)
    {
        var solar = Instance;
        var juego = EstadoJuego.Instance;
        var mision = MisionController.Instance;

        if (solar == null || juego == null) { motivo = "Coloca primero tu granja."; return false; }
        if (juego.TieneEdificio(e)) { motivo = "Ya tienes este edificio."; return false; }
        if (!EdificioDatos.EsAdorno(e) && (mision == null || !mision.SolarLibre))
        {
            motivo = "Termina la misión del pollito y retira el heno para tener sitio.";
            return false;
        }
        if (EdificioDatos.RequiereAmpliacion(e) && !juego.TieneEdificio(Edificio.Ampliacion))
        {
            motivo = e == Edificio.Silo
                ? "Compra primero la ampliación de granja: el silo va sobre el terreno nuevo, al lado del granero."
                : "Compra primero la ampliación de granja: el corral va sobre el terreno nuevo.";
            return false;
        }
        if (solar.Contenedor(e) == null || (EdificioDatos.EsAdorno(e) && solar.ModeloAdorno(e) == null))
        {
            motivo = "Falta asignar «" + EdificioDatos.Nombre(e) + "» en SolarEdificios.";
            return false;
        }
        motivo = "";
        return true;
    }

    // La llama la tienda. Devuelve false (y el motivo) si no se pudo comprar.
    public bool Comprar(Edificio e, out string mensaje)
    {
        if (!Disponible(e, out mensaje)) return false;

        var juego = EstadoJuego.Instance;
        int precio = EdificioDatos.Precio(e);
        if (!juego.GastarMonedas(precio)) { mensaje = "No te alcanzan las monedas."; return false; }

        juego.MarcarEdificio(e);
        Colocar(e, true);
        Ajustes.Vibrar(Haptica.Tipo.Celebracion);
        Guardado.GuardarAhora();
        mensaje = EdificioDatos.MensajeCompra(e, precio);
        return true;
    }

    void Colocar(Edificio e, bool animar)
    {
        var contenedor = Contenedor(e);
        if (contenedor == null || !colocados.Add(e)) return;

        var t = contenedor.transform;
        Vector3 escala = t.localScale;
        contenedor.SetActive(true);    // Corral ajusta el modelo al encenderse
        if (EdificioDatos.EsAdorno(e)) CrearAdorno(e, t);
        if (animar) StartCoroutine(Aparecer(t, escala));
    }

    // ---------- Adornos ----------

    GameObject ModeloAdorno(Edificio e) { return e == Edificio.Silo ? modeloSilo : modeloEspantapajaros; }

    void CrearAdorno(Edificio e, Transform contenedor)
    {
        var modelo = ModeloAdorno(e);
        if (modelo == null || contenedor.childCount > 0) return;

        float alto = e == Edificio.Silo ? altoSilo : altoEspantapajaros;
        // CrearNormalizado usa la mayor medida del modelo: en los dos es el alto. Deja el centro de la base en el contenedor.
        var hijo = ModeloUtil.CrearNormalizado(modelo, contenedor, alto, "Modelo" + e);
        hijo.localPosition = Vector3.zero;
        hijo.localRotation = Quaternion.identity;
        Apartar(contenedor);
    }

    // Mueve el adorno lo mínimo para que no toque ningún edificio, parcela o corral (comprado o no)
    // y para que quede dentro del suelo de la granja.
    void Apartar(Transform contenedor)
    {
        Transform raiz = contenedor.parent;
        if (raiz == null || !LimitesVisibles(contenedor, out _)) return;

        var obstaculos = new List<Rect>();
        foreach (Transform h in raiz)
        {
            if (h == contenedor || h.name == "Base" || h.name == "Ampliacion") continue;
            if (h.gameObject.activeInHierarchy)
            {
                if (h.GetComponent<SolarEdificios>() != null && henoOculto) continue;   // el solar del heno ya está vacío
                if (LimitesVisibles(h, out Bounds b)) obstaculos.Add(EnRaiz(raiz, h, b));
            }
            else if (EsEdificio(h.gameObject))
            {
                // Edificio aún no comprado: se reserva su sitio con la posición de sus piezas (vallas, modelo).
                obstaculos.Add(Reserva(raiz, h));
            }
        }

        Rect suelo = Suelo(raiz);
        for (int i = 0; i < 24; i++)
        {
            LimitesVisibles(contenedor, out Bounds propio);
            Rect r = EnRaiz(raiz, contenedor, propio);
            Vector2 empuje = Vector2.zero;
            foreach (var o in obstaculos)
            {
                Rect ob = new Rect(o.xMin - separacion, o.yMin - separacion, o.width + 2f * separacion, o.height + 2f * separacion);
                if (!ob.Overlaps(r)) continue;
                float izq = ob.xMin - r.xMax, der = ob.xMax - r.xMin, aba = ob.yMin - r.yMax, arr = ob.yMax - r.yMin;
                float dx = Mathf.Abs(izq) < Mathf.Abs(der) ? izq : der;
                float dz = Mathf.Abs(aba) < Mathf.Abs(arr) ? aba : arr;
                empuje = Mathf.Abs(dx) < Mathf.Abs(dz) ? new Vector2(dx, 0f) : new Vector2(0f, dz);
                break;
            }
            // Dentro del suelo (el borde gana a los obstáculos: nunca queda flotando fuera de la granja).
            if (suelo.width > 0f)
            {
                Rect m = new Rect(r.position + empuje, r.size);
                if (m.xMin < suelo.xMin + separacion) empuje.x += suelo.xMin + separacion - m.xMin;
                if (m.xMax > suelo.xMax - separacion) empuje.x -= m.xMax - (suelo.xMax - separacion);
                if (m.yMin < suelo.yMin + separacion) empuje.y += suelo.yMin + separacion - m.yMin;
                if (m.yMax > suelo.yMax - separacion) empuje.y -= m.yMax - (suelo.yMax - separacion);
            }
            if (empuje.sqrMagnitude < 1e-10f) break;
            contenedor.localPosition += new Vector3(empuje.x, 0f, empuje.y);   // el padre del contenedor es la raíz
        }
        if (Debug.isDebugBuild) Debug.Log("[Edificios] " + contenedor.name + " colocado en " + contenedor.localPosition.ToString("F3"));
    }

    // Límites en el espacio local de 'raiz' contando solo lo que se ve: los contenedores del prefab conservan
    // el cubo o cilindro de marcador con el renderer apagado, y ese cubo mide 1 × 1 (toda la granja).
    static bool LimitesVisibles(Transform raiz, out Bounds local)
    {
        local = new Bounds();
        bool primero = true;
        foreach (var r in raiz.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            Bounds b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var esquina = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                Vector3 p = raiz.InverseTransformPoint(esquina);
                if (primero) { local = new Bounds(p, Vector3.zero); primero = false; }
                else local.Encapsulate(p);
            }
        }
        return !primero;
    }

    // Los contenedores de la tienda (criadero, ampliación y corrales) cuentan como edificios aunque estén apagados.
    bool EsEdificio(GameObject go)
    {
        return go == criaderoCuy || go == corralCerdo || go == corralLlama || go == corralVaca || go == espantapajaros || go == silo;
    }

    // Suelo de la granja: la base, más el terreno nuevo si ya se compró.
    Rect Suelo(Transform raiz)
    {
        Rect suelo = new Rect();
        bool hay = false;
        foreach (string nombre in new[] { "Base", "Ampliacion" })
        {
            var t = raiz.Find(nombre);
            if (t == null || !t.gameObject.activeInHierarchy || !LimitesVisibles(t, out Bounds b)) continue;
            Rect r = EnRaiz(raiz, t, b);
            if (!hay) { suelo = r; hay = true; }
            else suelo = Rect.MinMaxRect(Mathf.Min(suelo.xMin, r.xMin), Mathf.Min(suelo.yMin, r.yMin),
                                         Mathf.Max(suelo.xMax, r.xMax), Mathf.Max(suelo.yMax, r.yMax));
        }
        return suelo;
    }

    // Rectángulo (x, z) en coordenadas de la raíz de unos límites medidos en el espacio local de 't'.
    static Rect EnRaiz(Transform raiz, Transform t, Bounds b)
    {
        float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            var esquina = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            Vector3 p = raiz.InverseTransformPoint(t.TransformPoint(esquina));
            x0 = Mathf.Min(x0, p.x); z0 = Mathf.Min(z0, p.z); x1 = Mathf.Max(x1, p.x); z1 = Mathf.Max(z1, p.z);
        }
        return Rect.MinMaxRect(x0, z0, x1, z1);
    }

    // Sitio de un edificio apagado: el rectángulo de las posiciones de sus piezas, más medio largo de valla.
    static Rect Reserva(Transform raiz, Transform edificio)
    {
        Vector3 p = raiz.InverseTransformPoint(edificio.position);
        Rect r = new Rect(p.x, p.z, 0f, 0f);
        foreach (Transform pieza in edificio)
        {
            Vector3 q = raiz.InverseTransformPoint(pieza.position);
            r = Rect.MinMaxRect(Mathf.Min(r.xMin, q.x), Mathf.Min(r.yMin, q.z), Mathf.Max(r.xMax, q.x), Mathf.Max(r.yMax, q.z));
        }
        const float margen = 0.03f;
        return Rect.MinMaxRect(r.xMin - margen, r.yMin - margen, r.xMax + margen, r.yMax + margen);
    }

#if UNITY_EDITOR
    // En el prefab los contenedores de los adornos están vacíos: se dibuja su sitio aproximado al seleccionar el heno.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.9f, 0.7f, 0.1f, 0.8f);
        if (espantapajaros != null) Gizmos.DrawWireCube(espantapajaros.transform.position + Vector3.up * altoEspantapajaros * 0.5f * transform.lossyScale.y,
            new Vector3(0.03f, altoEspantapajaros, 0.09f) * transform.lossyScale.x);
        if (silo != null) Gizmos.DrawWireCube(silo.transform.position + Vector3.up * altoSilo * 0.5f * transform.lossyScale.y,
            new Vector3(0.11f, altoSilo, 0.11f) * transform.lossyScale.x);
    }
#endif

    IEnumerator Aparecer(Transform t, Vector3 escalaFinal)
    {
        const float duracion = 0.5f;
        float x = 0f;
        while (x < duracion)
        {
            x += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(x / duracion) - 1f;
            float s = 1f + 2.70158f * k * k * k + 1.70158f * k * k;   // easeOutBack
            t.localScale = escalaFinal * Mathf.Max(0.01f, s);
            yield return null;
        }
        t.localScale = escalaFinal;
    }
}
