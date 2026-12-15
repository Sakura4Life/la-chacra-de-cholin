using System;
using System.Collections;
using UnityEngine;

[Serializable]
public class DatosGuardado
{
    public int version;          // 0 = partida anterior a las semillas
    public DatosEstado estado;
    public int tutorial;
    public int mision;
    public int entregadosBase;
    public float hora;
    public int dia;
    public DatosPedido pedido;   // pedido de la caja (null en partidas anteriores a la 12b-3)
    public DatosTerreno[] terrenos;   // huecos de cultivo (null en partidas anteriores a la 12c)
    public DatosGallina gallina;      // gallina y huevos (valido = false en partidas anteriores a la 12c)
    public DatosCorral[] corrales;    // animales de los corrales (null en partidas anteriores a la 13a)
    public bool enPausa;              // se guardó con el menú de pausa abierto
    public long fecha;                // cuándo se guardó (ticks de DateTime local; 0 en partidas anteriores a la 15)
}

// Hay 3 ranuras de partida. La 1 usa la clave de siempre ("guardado_v1"), así la partida que ya existía
// sigue ahí sin copiarla; la 2 y la 3 usan "guardado_v1_r2" y "guardado_v1_r3". La ranura elegida se recuerda.
// Al abrir el juego, el selector de partidas pide elegir una antes de cargar nada; para cambiar de partida
// se guarda la actual y se recarga la escena con la nueva ranura.
public class Guardado : MonoBehaviour
{
    public const int Ranuras = 3;
    const string ClaveRanura = "partida_activa";
    static bool bloqueado;
    static bool cargado;         // no se guarda nada hasta haber cargado la ranura elegida
    static int ranura;           // 0 = aún no se leyó

    // Se elige una vez por sesión (al abrir el juego); al recargar la escena para cambiar de partida ya está elegida.
    public static bool RanuraElegida { get; private set; }

    public static int Ranura
    {
        get
        {
            if (ranura == 0) ranura = Mathf.Clamp(PlayerPrefs.GetInt(ClaveRanura, 1), 1, Ranuras);
            return ranura;
        }
    }

    static string ClaveDe(int r) { return r <= 1 ? "guardado_v1" : "guardado_v1_r" + r; }
    static string Clave => ClaveDe(Ranura);

    public static bool Existe(int r) { return PlayerPrefs.HasKey(ClaveDe(r)); }

    // Datos de una ranura para mostrarlos en el selector (null si está vacía o no se puede leer).
    public static DatosGuardado Leer(int r)
    {
        if (!Existe(r)) return null;
        try { return JsonUtility.FromJson<DatosGuardado>(PlayerPrefs.GetString(ClaveDe(r))); }
        catch { return null; }
    }

    [SerializeField] float segundosAutoguardado = 20f;
    [Tooltip("Máximo de horas que avanzan los cultivos y la gallina mientras el juego está cerrado.")]
    [SerializeField] float maxHorasFuera = 24f;

    float proximo;
    bool listo;

    void Awake()
    {
        PausaJuego.Limpiar();
        PedidosCaja.Limpiar();
        Terreno.Limpiar();
        Gallina.Limpiar();
        Corral.Limpiar();
        RelojReal.TopeSegundos = Mathf.Max(0f, maxHorasFuera) * 3600f;
        bloqueado = false;
        cargado = false;
    }

    IEnumerator Start()
    {
        yield return null;   // deja que los demás scripts hagan su Start primero
        if (!RanuraElegida)
        {
            SelectorPartidaUI.Abrir(true);
            while (!RanuraElegida) yield return null;
        }
        Cargar();
        cargado = true;
        listo = true;
        proximo = Time.unscaledTime + segundosAutoguardado;
    }

    void Update()
    {
        if (!listo || Time.unscaledTime < proximo) return;
        proximo = Time.unscaledTime + segundosAutoguardado;
        GuardarAhora();
    }

    void OnApplicationPause(bool pausada) { if (pausada && listo) GuardarAhora(); }
    void OnApplicationQuit() { if (listo) GuardarAhora(); }

    public static void GuardarAhora()
    {
        if (bloqueado || !cargado) return;

        var juego = EstadoJuego.Instance;
        var tutorial = TutorialController.Instance;
        var mision = MisionController.Instance;
        var hora = HoraVirtual.Instance;
        if (juego == null || tutorial == null || mision == null) return;

        var datos = new DatosGuardado
        {
            version = 3,
            estado = juego.Exportar(),
            tutorial = tutorial.PasoActual,
            mision = mision.PasoActual,
            entregadosBase = mision.EntregadosBase,
            hora = hora != null ? hora.Progreso : 0f,
            dia = hora != null ? hora.Dia : 1,
            pedido = PedidosCaja.Exportar(),
            terrenos = Terreno.ExportarTodos(),
            gallina = Gallina.Exportar(),
            corrales = Corral.ExportarTodos(),
            enPausa = PausaJuego.MenuAbierto || PausaJuego.PendienteReabrir,
            fecha = DateTime.Now.Ticks
        };

        PlayerPrefs.SetString(Clave, JsonUtility.ToJson(datos));
        PlayerPrefs.Save();
    }

    // Elige la ranura. Al abrir el juego solo deja seguir la carga; con una partida ya cargada, la guarda
    // y recarga la escena con la nueva ranura (así no se mezcla nada de una partida con otra).
    public static void Elegir(int r)
    {
        r = Mathf.Clamp(r, 1, Ranuras);
        bool habiaPartida = cargado;
        if (habiaPartida) GuardarAhora();

        ranura = r;
        PlayerPrefs.SetInt(ClaveRanura, r);
        PlayerPrefs.Save();
        RanuraElegida = true;

        if (habiaPartida) Recargar();
    }

    // Borra una ranura. Si es la que se está jugando, empieza de cero en esa misma ranura (con el tutorial).
    public static void BorrarRanura(int r)
    {
        bool actual = cargado && r == Ranura;
        if (actual) bloqueado = true;   // que el autoguardado no la vuelva a escribir
        PlayerPrefs.DeleteKey(ClaveDe(r));
        PlayerPrefs.Save();
        if (actual) Recargar();
    }

    // Borra la partida que se está jugando.
    public static void Borrar() { BorrarRanura(Ranura); }

    static void Recargar()
    {
        PausaJuego.Limpiar();
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    // Adapta partidas antiguas al formato actual.
    static void Migrar(DatosGuardado d)
    {
        if (d.version < 2)
        {
            // Se insertó el paso "BuscarSemillas" después de "Inactiva" en la misión.
            if (d.mision >= 1) d.mision++;

            // Quien ya tenía la llave jugaba con tomates ilimitados: se le dan semillas para seguir.
            if (d.estado != null && d.estado.semillasCultivo == null)
            {
                d.estado.semillasCultivo = new int[System.Enum.GetValues(typeof(Cultivo)).Length];
                if (d.estado.llave) d.estado.semillasCultivo[(int)Cultivo.Tomate] = 10;
            }
            d.version = 2;
        }

        if (d.version < 3)
        {
            // Fase 12b: el cultivo inicial pasó a ser el choclo y la gallina solo come choclo.
            // Quien ya tenía la llave recibe 12 semillas de choclo (las mismas que da Cholin).
            // Las cosechas por cultivo y los cultivos desbloqueados los calcula EstadoJuego.Importar.
            if (d.estado != null && d.estado.llave)
            {
                if (d.estado.semillasCultivo == null || d.estado.semillasCultivo.Length < System.Enum.GetValues(typeof(Cultivo)).Length)
                    d.estado.semillasCultivo = new int[System.Enum.GetValues(typeof(Cultivo)).Length];
                d.estado.semillasCultivo[(int)Cultivo.Maiz] += 12;
            }
            d.version = 3;
        }
    }

    void Cargar()
    {
        if (!PlayerPrefs.HasKey(Clave)) return;

        var datos = JsonUtility.FromJson<DatosGuardado>(PlayerPrefs.GetString(Clave));
        if (datos == null) return;
        Migrar(datos);

        if (EstadoJuego.Instance != null) EstadoJuego.Instance.Importar(datos.estado);
        if (TutorialController.Instance != null) TutorialController.Instance.Restaurar(datos.tutorial);
        if (MisionController.Instance != null) MisionController.Instance.Restaurar(datos.mision, datos.entregadosBase);
        if (HoraVirtual.Instance != null) HoraVirtual.Instance.Restaurar(datos.hora, datos.dia);
        if (datos.enPausa)
        {
            // Salió con el menú de pausa abierto: ese tiempo no cuenta y el menú vuelve al colocar la granja.
            RelojReal.IgnorarFuera = true;
            PausaJuego.PendienteReabrir = true;
        }
        PedidosCaja.Preparar(datos.pedido);
        Terreno.Preparar(datos.terrenos);
        Gallina.Preparar(datos.gallina);
        Corral.Preparar(datos.corrales);

        if (TutorialController.Instance != null)
            TutorialController.Instance.Avisar("Partida " + Ranura + " cargada. Escanea el piso para colocar tu granja.", 4f);
    }
}