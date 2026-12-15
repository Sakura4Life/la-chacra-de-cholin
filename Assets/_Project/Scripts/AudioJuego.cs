using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Todo el sonido del juego que no es la voz de los animales: música y ambiente en bucle, efectos de la
// interfaz (2D) y efectos de la granja (3D, salen del lugar donde pasan). Se crea solo al arrancar y no hay
// que ponerlo en la escena. Los clips salen de Assets/Resources/Audio/<carpeta> (ver CatalogoSonidos):
// para cambiar un sonido basta con reemplazar los archivos de su carpeta.
//
// Uso desde otros scripts:  AudioJuego.Ui(AudioJuego.Comprar);   AudioJuego.En(AudioJuego.Sembrar, posicion);
public class AudioJuego : MonoBehaviour
{
    // ---------- Carpetas (dentro de Resources/Audio) ----------
    public const string Click = "Efectos/Interfaz/Click";
    public const string Error = "Efectos/Interfaz/Error";
    public const string AbrirTienda = "Efectos/Tienda/Abrir";
    public const string Comprar = "Efectos/Tienda/Comprar";
    public const string Vender = "Efectos/Tienda/Vender";
    public const string AbrirPedido = "Efectos/Pedidos/Abrir";
    public const string Entregar = "Efectos/Pedidos/Entregar";
    public const string CompletarPedido = "Efectos/Pedidos/Completar";   // la caja se lleva el pedido (celebración)
    public const string AbrirGranero = "Efectos/Granero/Abrir";          // puerta de cobertizo
    public const string Sembrar = "Efectos/Granja/Sembrar";
    public const string Regar = "Efectos/Granja/Regar";
    public const string Cosechar = "Efectos/Granja/Cosechar";
    public const string Pozo = "Efectos/Granja/Pozo";
    public const string AbrirCorral = "Efectos/Corral/Abrir";
    public const string Recoger = "Efectos/Corral/Recoger";
    public const string Comer = "Efectos/Corral/Comer";
    public const string Pio = "Efectos/Pio";
    public const string Foto = "Efectos/Interfaz/Foto";
    public const string Aviso = "Efectos/Interfaz/Aviso";
    const string CarpetaMusica = "Musica";
    const string CarpetaAmbiente = "Ambiente";

    // ---------- Volúmenes (mezcla, en nivel Alto; Normal es el 70 %) ----------
    const float VolMusica = 0.43f;
    const float VolAmbiente = 0.78f;
    const float VolInterfaz = 1f;
    const float VolMundo = 1f;
    const float Fundido = 1.5f;       // segundos para subir o bajar música y ambiente

    static readonly Dictionary<string, float> volumenPropio = new Dictionary<string, float>
    {
        { Click, 0.55f }, { Error, 0.8f }, { Comer, 0.7f }, { Pozo, 0.45f }, { Regar, 0.85f }, { Foto, 0.9f }, { Aviso, 0.8f }
    };

    static AudioJuego instancia;

    AudioSource musica, ambiente, interfaz;
    readonly List<AudioSource> mundo = new List<AudioSource>();
    int siguienteMundo;
    bool arrancado;                     // la música empieza al colocar la granja por primera vez
    int frameUltimoEfecto = -1;         // si un botón ya sonó con su efecto propio, no suena además el clic

    readonly HashSet<Button> botones = new HashSet<Button>();
    float proximoEscaneo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (instancia != null) return;
        var go = new GameObject("AudioJuego");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<AudioJuego>();
    }

    void Awake()
    {
        musica = Fuente2D("Musica", true);
        ambiente = Fuente2D("Ambiente", true);
        interfaz = Fuente2D("Interfaz", false);
        interfaz.volume = 1f;   // (Fuente2D la crea en 0 para el fundido de música y ambiente: los efectos 2D no se oían)
        // En pausa se detienen música, ambiente, animales y efectos; solo suenan los botones del menú.
        interfaz.ignoreListenerPause = true;

        for (int i = 0; i < 6; i++)
        {
            var hijo = new GameObject("Mundo" + i);
            hijo.transform.SetParent(transform, false);
            var f = hijo.AddComponent<AudioSource>();
            f.playOnAwake = false;
            f.spatialBlend = 0.75f;     // se nota de dónde viene, pero siempre se oye (es tu propia acción)
            f.dopplerLevel = 0f;
            f.rolloffMode = AudioRolloffMode.Custom;
            f.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.1f, 1f), new Keyframe(0.4f, 0.55f), new Keyframe(1f, 0.25f)));
            mundo.Add(f);
        }
        proximoEscaneo = Time.unscaledTime + 0.5f;
    }

    void OnDestroy() { if (instancia == this) instancia = null; }

    AudioSource Fuente2D(string nombre, bool bucle)
    {
        var hijo = new GameObject(nombre);
        hijo.transform.SetParent(transform, false);
        var f = hijo.AddComponent<AudioSource>();
        f.playOnAwake = false;
        f.loop = bucle;
        f.spatialBlend = 0f;
        f.volume = 0f;
        return f;
    }

    // ---------- API ----------

    // Efecto de interfaz (2D).
    public static void Ui(string ruta, float volumen = 1f)
    {
        // Todo lo que no se puede hacer (sin monedas, sin agua, sin semillas...) suena con Error: además vibra.
        if (ruta == Error) Ajustes.Vibrar(Haptica.Tipo.Error);

        float nivel = Ajustes.Factor(Ajustes.Efectos);
        var clip = instancia != null && nivel > 0f ? CatalogoSonidos.Azar(ruta) : null;
        if (ruta != Click && Debug.isDebugBuild)
            Debug.Log("[Audio] " + ruta + " → " + (instancia == null ? "SIN AudioJuego" : clip == null ? "sin clip (" + CatalogoSonidos.Carpeta(ruta).Length + " en la carpeta)" : clip.name + " " + clip.loadState)
                      + " · vol " + (VolInterfaz * nivel * Propio(ruta) * volumen).ToString("0.00") + " · general " + AudioListener.volume.ToString("0.00")
                      + (AudioListener.pause ? " · PAUSA" : "") + (instancia != null && !instancia.interfaz.isActiveAndEnabled ? " · fuente apagada" : ""));
        if (instancia == null || nivel <= 0f || clip == null) return;
        instancia.frameUltimoEfecto = Time.frameCount;
        instancia.interfaz.PlayOneShot(clip, VolInterfaz * nivel * Propio(ruta) * volumen);
    }

    // Efecto en un punto de la granja (3D).
    public static void En(string ruta, Vector3 posicion, float volumen = 1f)
    {
        float nivel = Ajustes.Factor(Ajustes.Efectos);
        if (instancia == null || nivel <= 0f) return;
        var clip = CatalogoSonidos.Azar(ruta);
        if (clip == null) return;
        instancia.frameUltimoEfecto = Time.frameCount;

        var f = instancia.mundo[instancia.siguienteMundo];
        instancia.siguienteMundo = (instancia.siguienteMundo + 1) % instancia.mundo.Count;

        float escala = RaizGranja.Instance != null ? Mathf.Max(0.05f, RaizGranja.Instance.transform.lossyScale.x) : 0.5f;
        f.minDistance = 0.3f * escala;
        f.maxDistance = 4f * escala;
        f.transform.position = posicion;
        f.pitch = Random.Range(0.95f, 1.05f);
        f.PlayOneShot(clip, VolMundo * nivel * Propio(ruta) * volumen);
    }

    static float Propio(string ruta)
    {
        return volumenPropio.TryGetValue(ruta, out float v) ? v : 1f;
    }

    // ---------- Música y ambiente ----------

    void Update()
    {
        if (!arrancado && ControladorGranja.GranjaColocada) Arrancar();

        AudioListener.volume = Ajustes.FactorGeneral;   // volumen general

        if (arrancado)
        {
            float objetivoMusica = VolMusica * Ajustes.Factor(Ajustes.Musica);
            float objetivoAmbiente = VolAmbiente * Ajustes.Factor(Ajustes.Ambiente);
            Acercar(musica, objetivoMusica);
            Acercar(ambiente, objetivoAmbiente);
        }

        if (Time.unscaledTime >= proximoEscaneo)
        {
            proximoEscaneo = Time.unscaledTime + 0.5f;
            EngancharBotones();
        }
    }

    void Arrancar()
    {
        arrancado = true;
        Empezar(musica, CarpetaMusica);
        Empezar(ambiente, CarpetaAmbiente);
    }

    static void Empezar(AudioSource f, string carpeta)
    {
        var clip = CatalogoSonidos.Azar(carpeta);
        if (clip == null) return;
        f.clip = clip;
        f.volume = 0f;
        f.Play();
    }

    // Sube o baja el volumen poco a poco (con tiempo real: funciona también en pausa).
    static void Acercar(AudioSource f, float objetivo)
    {
        if (f.clip == null) return;
        float paso = Time.unscaledDeltaTime / Fundido;
        f.volume = Mathf.MoveTowards(f.volume, objetivo, paso);

        // Apagada del todo: se pausa para no gastar; al encenderla sigue donde iba.
        if (objetivo <= 0f && f.volume <= 0f)
        {
            if (f.isPlaying) f.Pause();
        }
        else if (!f.isPlaying && (!AudioListener.pause || f.ignoreListenerPause))
        {
            f.UnPause();
        }
    }

    // ---------- Clic de todos los botones ----------

    // Busca botones nuevos (las ventanas crean filas al abrirse) y les añade el clic. El clic se añade después de
    // la acción del botón: si esa acción ya hizo su propio sonido (comprar, abrir la tienda...), el clic se calla.
    void EngancharBotones()
    {
        botones.RemoveWhere(b => b == null);
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!botones.Add(b)) continue;
            b.onClick.AddListener(AlPulsar);
        }
    }

    void AlPulsar()
    {
        if (frameUltimoEfecto == Time.frameCount) return;
        Ui(Click);
    }
}
