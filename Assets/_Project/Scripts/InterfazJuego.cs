using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// HUD del juego, armado por código sobre el Canvas de la escena (no hay que tocar la escena):
//   arriba:   monedas · hora · agua · pausa, y debajo el aviso de pedido nuevo
//   derecha:  heno · tienda · foto · reubicar
//   abajo:    mensajes de Cholin y el inventario rápido de 6 casillas
// Los botones y textos antiguos se esconden y sus funciones se reutilizan (el botón nuevo pulsa el antiguo).
// También da el estilo común (fuente, esquinas redondeadas, colores) al resto de ventanas.
public class InterfazJuego : MonoBehaviour
{
    public static InterfazJuego Instance { get; private set; }

    // ---------- Montaje automático en cada carga de escena ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
    }

    static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        if (Instance != null) return;
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
            if (c.transform.Find("HUD") == null) continue;
            c.gameObject.AddComponent<InterfazJuego>();
            return;
        }
    }

    // ---------- Medidas (unidades del Canvas, referencia 1080 x 1920) ----------
    const float Margen = 36f;
    const float AltoBarra = 120f;
    const float ArribaBarra = 40f;
    const float LadoBoton = 136f;
    const float PasoBoton = 218f;
    const float CasillaInv = 148f;
    const float EspacioInv = 14f;
    const float AltoInv = 196f;
    const float AbajoInv = 40f;
    const float AnchoBarra = 290f + 16f + 270f + 16f + 230f + 16f + AltoBarra;   // monedas, hora, agua y pausa
    const float AnchoInv = Inventario.Casillas * CasillaInv + (Inventario.Casillas - 1) * EspacioInv + 44f;
    const float MargenPantalla = 24f;   // espacio mínimo hasta el borde de la pantalla
    const float AltoCholin = 210f;

    // ---------- Referencias a la interfaz antigua ----------
    CanvasGroup hudViejo;
    TMP_Text horaVieja;
    Button pausaVieja, tiendaVieja, reubicarVieja, reiniciarVieja;
    TMP_Text mensajeEscaneo;

    // ---------- Interfaz nueva ----------
    RectTransform seguro;
    CanvasGroup grupo;
    TMP_Text textoMonedas, textoHora, textoAgua, textoBonus;
    Image iconoHora;
    RectTransform pastillaMonedas, chipBonus;
    Sprite sol, atardecer, luna;

    class BotonLateral { public RectTransform raiz; public Button boton; public TMP_Text insignia; public GameObject fondoInsignia; }
    BotonLateral botonHeno, botonTienda, botonFoto, botonReubicar;
    readonly List<BotonLateral> lateral = new List<BotonLateral>();

    class Casilla
    {
        public RectTransform raiz;
        public Image fondo, icono, anillo, estrella;
        public TMP_Text cantidad;
        public GameObject insignia;
        public ItemInv item;
        public bool ocupada;
    }
    readonly List<Casilla> casillas = new List<Casilla>();
    RectTransform barraInventario, raizInventario, barraSuperior, panelCholin;
    float escalaBarra = 1f, escalaInv = 1f, ultimoAncho = -1f;
    CanvasGroup globo;
    TMP_Text textoGlobo;
    float ocultarGlobo;

    // Aviso de pedido nuevo
    CanvasGroup aviso;
    TMP_Text textoAvisoRecompensa;
    Coroutine rutinaAviso;
    PedidosCaja cajaAviso;

    // Fondo del mensaje de escaneo
    Image fondoMensaje;

    int ultimasMonedas = -1;

    // Monedas de una entrega que todavía "vuelan" hacia el contador (EfectoEntrega las va soltando al llegar).
    int monedasRetenidas;
    float limiteRetencion;
    RectTransform iconoMonedas;
    public RectTransform IconoMonedas => iconoMonedas;
    float pulsoMonedas;
    float proximoEstilo, proximoRefresco;
    Rect ultimaZonaSegura;

    void Awake()
    {
        Instance = this;
        sol = EstiloUI.Icono("sol");
        atardecer = EstiloUI.Icono("atardecer");
        luna = EstiloUI.Icono("luna");
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (EstadoJuego.Instance != null) EstadoJuego.Instance.OnCambio -= RefrescarInventario;
        PedidosCaja.OnPedidoNuevo -= MostrarAvisoPedido;
    }

    void Start()
    {
        Transform canvas = transform;
        var hud = Buscar(canvas, "HUD");
        hudViejo = hud != null ? hud.GetComponent<CanvasGroup>() : null;
        horaVieja = Componente<TMP_Text>(canvas, "TextoHora");
        pausaVieja = Componente<Button>(canvas, "BotonPausa");
        tiendaVieja = Componente<Button>(canvas, "BotonTienda");
        reubicarVieja = Componente<Button>(canvas, "BotonReubicar");
        reiniciarVieja = Componente<Button>(canvas, "BotonReiniciar");
        mensajeEscaneo = Componente<TMP_Text>(canvas, "Mensaje");

        EsconderAntiguos(canvas, hud);
        ConstruirHud(canvas, hud);
        EstilizarCholin(canvas);
        EstilizarVentanasDeEscena(canvas);
        EstilizarMensaje();

        if (EstadoJuego.Instance != null) EstadoJuego.Instance.OnCambio += RefrescarInventario;
        PedidosCaja.OnPedidoNuevo += MostrarAvisoPedido;
        EfectoEntrega.Instalar(GetComponent<Canvas>());

        RefrescarInventario();
        Refrescar();
        EstiloUI.Restilizar(canvas);
    }

    // ---------- Búsqueda ----------

    static Transform Buscar(Transform raiz, string nombre)
    {
        if (raiz.name == nombre) return raiz;
        foreach (Transform h in raiz)
        {
            var r = Buscar(h, nombre);
            if (r != null) return r;
        }
        return null;
    }

    static T Componente<T>(Transform raiz, string nombre) where T : Component
    {
        var t = Buscar(raiz, nombre);
        return t != null ? t.GetComponent<T>() : null;
    }

    // Esconde sin desactivar: otros scripts siguen activándolos y desactivándolos, y el botón nuevo los imita.
    static void Invisible(Component c)
    {
        if (c == null) return;
        var g = c.GetComponent<CanvasGroup>();
        if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
        g.alpha = 0f;
        g.interactable = false;
        g.blocksRaycasts = false;
    }

    void EsconderAntiguos(Transform canvas, Transform hud)
    {
        if (hud != null)
        {
            var fondo = hud.GetComponent<Image>();
            if (fondo != null) fondo.enabled = false;
            foreach (var nombre in new[] { "TextoMonedas", "TextoHora", "TextoAgua", "PanelInventario", "SelectorSemillas" })
            {
                var t = Buscar(hud, nombre);
                if (t != null) t.gameObject.SetActive(false);
            }
        }
        Invisible(pausaVieja);
        Invisible(tiendaVieja);
        Invisible(reubicarVieja);
        Invisible(reiniciarVieja);   // ahora está en el menú de pausa
    }

    // ---------- Construcción del HUD ----------

    void ConstruirHud(Transform canvas, Transform hud)
    {
        var raiz = EstiloUI.Hijo("HudChacra", canvas);
        EstiloUI.Estirar(raiz);
        if (hud != null) raiz.SetSiblingIndex(hud.GetSiblingIndex() + 1);
        grupo = raiz.gameObject.AddComponent<CanvasGroup>();

        seguro = EstiloUI.Hijo("ZonaSegura", raiz);
        AjustarZonaSegura();

        ConstruirBarraSuperior();
        ConstruirAvisoPedido();
        ConstruirLateral();
        ConstruirInventario();
    }

    void AjustarZonaSegura()
    {
        Rect z = Screen.safeArea;
        if (z == ultimaZonaSegura || Screen.width <= 0 || Screen.height <= 0) return;
        ultimaZonaSegura = z;
        seguro.anchorMin = new Vector2(z.xMin / Screen.width, z.yMin / Screen.height);
        seguro.anchorMax = new Vector2(z.xMax / Screen.width, z.yMax / Screen.height);
        seguro.offsetMin = Vector2.zero;
        seguro.offsetMax = Vector2.zero;
    }

    RectTransform Pastilla(string nombre, Sprite icono, float x, float ancho, out TMP_Text texto, out Image imagenIcono)
    {
        var img = EstiloUI.Imagen(barraSuperior, nombre, EstiloUI.Pastilla, AltoBarra / 2f);
        var rt = img.rectTransform;
        EstiloUI.Colocar(rt, new Vector2(0f, 1f), new Vector2(x, 0f), new Vector2(ancho, AltoBarra));
        EstiloUI.PonerSombra(rt, 14f, 6f, 0.35f);
        img.raycastTarget = false;

        imagenIcono = EstiloUI.Icono(rt, "Icono", icono, 78f);
        EstiloUI.Colocar(imagenIcono.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(78f, 78f));

        texto = EstiloUI.Texto(rt, "Valor", 50f, TextAlignmentOptions.MidlineLeft, EstiloUI.ColorTexto, 30f);
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        var tr = texto.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(112f, 0f);
        tr.offsetMax = new Vector2(-20f, 0f);
        return rt;
    }

    void ConstruirBarraSuperior()
    {
        // Todo va dentro de una barra que se encoge si la pantalla es más angosta (ver Ajustar).
        barraSuperior = EstiloUI.Hijo("BarraSuperior", seguro);
        EstiloUI.Colocar(barraSuperior, new Vector2(0.5f, 1f), new Vector2(0f, -ArribaBarra), new Vector2(AnchoBarra, AltoBarra));

        float x = 0f;
        pastillaMonedas = Pastilla("Monedas", EstiloUI.Icono("moneda"), x, 290f, out textoMonedas, out Image icMonedas);
        iconoMonedas = icMonedas.rectTransform;
        x += 290f + 16f;
        Pastilla("Hora", sol, x, 270f, out textoHora, out iconoHora);
        x += 270f + 16f;
        Pastilla("Agua", EstiloUI.Icono("agua"), x, 230f, out textoAgua, out _);

        // Pausa: círculo a la derecha
        var p = EstiloUI.Imagen(barraSuperior, "Pausa", EstiloUI.Pastilla);
        p.sprite = EstiloUI.Circulo;
        EstiloUI.Colocar(p.rectTransform, new Vector2(1f, 1f), Vector2.zero, new Vector2(AltoBarra, AltoBarra));
        EstiloUI.PonerSombra(p.rectTransform, 14f, 6f, 0.35f);
        var b = p.gameObject.AddComponent<Button>();
        b.targetGraphic = p;
        EstiloUI.Pulsable(b);
        b.onClick.AddListener(() => { if (pausaVieja != null) pausaVieja.onClick.Invoke(); });
        var ic = EstiloUI.Icono(p.transform, "Icono", EstiloUI.Icono("pausa"), 64f);
        EstiloUI.Colocar(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));

        // Bonificador activo: chip dorado bajo las monedas
        var chip = EstiloUI.Imagen(seguro, "Bonus", new Color(0.96f, 0.72f, 0.24f, 0.95f), 32f);
        chipBonus = chip.rectTransform;
        chip.raycastTarget = false;
        EstiloUI.Colocar(chipBonus, new Vector2(0f, 1f), new Vector2(Margen, -(ArribaBarra + AltoBarra + 130f)), new Vector2(420f, 64f));
        var estrella = EstiloUI.Icono(chipBonus, "Estrella", EstiloUI.Icono("estrella"), 44f);
        EstiloUI.Colocar(estrella.rectTransform, new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(44f, 44f));
        textoBonus = EstiloUI.Texto(chipBonus, "Texto", 32f, TextAlignmentOptions.MidlineLeft, EstiloUI.ColorTextoAcento, 22f);
        var tb = textoBonus.rectTransform;
        tb.anchorMin = Vector2.zero; tb.anchorMax = Vector2.one;
        tb.offsetMin = new Vector2(66f, 0f); tb.offsetMax = new Vector2(-14f, 0f);
        chipBonus.gameObject.SetActive(false);
    }

    void ConstruirAvisoPedido()
    {
        var img = EstiloUI.Imagen(seguro, "AvisoPedido", EstiloUI.Pastilla, 46f);
        var rt = img.rectTransform;
        EstiloUI.Colocar(rt, new Vector2(0.5f, 1f), new Vector2(0f, -(ArribaBarra + AltoBarra + 22f)), new Vector2(620f, 96f));
        aviso = img.gameObject.AddComponent<CanvasGroup>();
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        EstiloUI.Pulsable(b);
        b.onClick.AddListener(AbrirPedido);

        var icono = EstiloUI.Icono(rt, "Icono", EstiloUI.Icono("pedido"), 62f);
        EstiloUI.Colocar(icono.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(62f, 62f));

        var texto = EstiloUI.Texto(rt, "Texto", 40f, TextAlignmentOptions.MidlineLeft, EstiloUI.ColorTexto, 26f);
        texto.text = "Nuevo pedido";
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        var tr = texto.rectTransform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(104f, 0f); tr.offsetMax = new Vector2(-200f, 0f);

        var moneda = EstiloUI.Icono(rt, "Moneda", EstiloUI.Icono("moneda"), 52f);
        EstiloUI.Colocar(moneda.rectTransform, new Vector2(1f, 0.5f), new Vector2(-136f, 0f), new Vector2(52f, 52f));
        textoAvisoRecompensa = EstiloUI.Texto(rt, "Recompensa", 42f, TextAlignmentOptions.MidlineLeft, EstiloUI.Acento, 26f);
        textoAvisoRecompensa.textWrappingMode = TextWrappingModes.NoWrap;
        EstiloUI.Colocar(textoAvisoRecompensa.rectTransform, new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(118f, 80f));

        aviso.alpha = 0f;
        aviso.blocksRaycasts = false;
        aviso.interactable = false;
        img.gameObject.SetActive(false);
    }

    BotonLateral CrearLateral(string nombre, string etiqueta, Sprite icono, Color anillo, float tamanoIcono,
                              UnityEngine.Events.UnityAction alPulsar)
    {
        var bl = new BotonLateral();
        bl.raiz = EstiloUI.Hijo(nombre, seguro);
        EstiloUI.Colocar(bl.raiz, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(LadoBoton + 40f, LadoBoton + 56f));

        var borde = EstiloUI.Imagen(bl.raiz, "Anillo", anillo);
        borde.sprite = EstiloUI.Circulo;
        borde.raycastTarget = false;
        EstiloUI.Colocar(borde.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(LadoBoton, LadoBoton));
        EstiloUI.PonerSombra(borde.rectTransform, 14f, 6f, 0.4f);

        var circulo = EstiloUI.Imagen(borde.transform, "Fondo", EstiloUI.Pastilla);
        circulo.sprite = EstiloUI.Circulo;
        EstiloUI.Colocar(circulo.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LadoBoton - 9f, LadoBoton - 9f));
        var ic = EstiloUI.Icono(circulo.transform, "Icono", icono, tamanoIcono);
        EstiloUI.Colocar(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tamanoIcono, tamanoIcono));

        bl.boton = circulo.gameObject.AddComponent<Button>();
        bl.boton.targetGraphic = circulo;
        bl.boton.onClick.AddListener(alPulsar);
        borde.gameObject.AddComponent<Rebote>();
        // El toque lo recibe el círculo interior; el rebote lo hace el anillo (que lo contiene).
        circulo.gameObject.AddComponent<ReenviarRebote>();

        var fondoEtiqueta = EstiloUI.Imagen(bl.raiz, "Etiqueta", new Color(0.14f, 0.16f, 0.19f, 0.88f), 22f);
        fondoEtiqueta.raycastTarget = false;
        EstiloUI.Colocar(fondoEtiqueta.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(LadoBoton + 30f, 46f));
        var t = EstiloUI.Texto(fondoEtiqueta.transform, "Texto", 30f, TextAlignmentOptions.Center, EstiloUI.ColorTexto, 20f);
        EstiloUI.Estirar(t.rectTransform, 2f);
        t.text = etiqueta;

        lateral.Add(bl);
        return bl;
    }

    void ConstruirLateral()
    {
        botonHeno = CrearLateral("BotonHeno", "Heno", Inventario.Icono(ItemInv.Heno), EstiloUI.Paja, 96f, () => HenoUI.Abrir());
        // Insignia con las raciones de heno
        var ins = EstiloUI.Imagen(botonHeno.raiz, "Insignia", EstiloUI.Acento, 24f);
        ins.raycastTarget = false;
        EstiloUI.Colocar(ins.rectTransform, new Vector2(1f, 1f), new Vector2(-6f, 4f), new Vector2(64f, 48f));
        botonHeno.insignia = EstiloUI.Texto(ins.transform, "Texto", 30f, TextAlignmentOptions.Center, EstiloUI.ColorTextoAcento, 18f);
        EstiloUI.Estirar(botonHeno.insignia.rectTransform, 2f);
        botonHeno.fondoInsignia = ins.gameObject;

        botonTienda = CrearLateral("BotonTiendaNuevo", "Tienda", EstiloUI.Icono("tienda"), EstiloUI.Acento, 70f,
            () => { if (tiendaVieja != null) tiendaVieja.onClick.Invoke(); });
        botonFoto = CrearLateral("BotonFoto", "Foto", EstiloUI.Icono("foto"), EstiloUI.Azul, 70f, TomarFoto);
        botonReubicar = CrearLateral("BotonReubicarNuevo", "Reubicar", EstiloUI.Icono("reubicar"), EstiloUI.Verde, 70f,
            () => { if (reubicarVieja != null) reubicarVieja.onClick.Invoke(); });
    }

    void ConstruirInventario()
    {
        // Contenedor que se encoge en pantallas angostas (ver Ajustar); el globo va dentro para moverse con él.
        raizInventario = EstiloUI.Hijo("InventarioRapido", seguro);
        EstiloUI.Colocar(raizInventario, new Vector2(0.5f, 0f), new Vector2(0f, AbajoInv), new Vector2(AnchoInv, AltoInv));
        var barra = EstiloUI.Imagen(raizInventario, "Inventario", EstiloUI.Pastilla, 46f);
        barraInventario = barra.rectTransform;
        EstiloUI.Estirar(barraInventario);
        EstiloUI.PonerSombra(barraInventario, 18f, 8f, 0.45f);

        for (int i = 0; i < Inventario.Casillas; i++)
        {
            int indice = i;
            var c = new Casilla();
            c.fondo = EstiloUI.Imagen(barraInventario, "Casilla" + i, EstiloUI.Ranura, 30f);
            c.raiz = c.fondo.rectTransform;
            float x = 22f + i * (CasillaInv + EspacioInv);
            EstiloUI.Colocar(c.raiz, new Vector2(0f, 0.5f), new Vector2(x, 6f), new Vector2(CasillaInv, CasillaInv));
            var b = c.fondo.gameObject.AddComponent<Button>();
            b.targetGraphic = c.fondo;
            EstiloUI.Pulsable(b);
            b.onClick.AddListener(() => TocarCasilla(indice));

            c.icono = EstiloUI.Icono(c.raiz, "Icono", null, 118f);
            EstiloUI.Colocar(c.icono.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(118f, 118f));

            c.anillo = EstiloUI.Imagen(c.raiz, "Elegida", EstiloUI.Acento);
            EstiloUI.Redondear(c.anillo, 30f, true);
            c.anillo.raycastTarget = false;
            EstiloUI.Estirar(c.anillo.rectTransform, -3f);

            c.estrella = EstiloUI.Icono(c.raiz, "Estrella", EstiloUI.Icono("estrella"), 46f);
            EstiloUI.Colocar(c.estrella.rectTransform, new Vector2(0f, 1f), new Vector2(-10f, 12f), new Vector2(46f, 46f));

            var ins = EstiloUI.Imagen(c.raiz, "Cantidad", new Color(0.10f, 0.11f, 0.13f, 0.92f), 20f);
            ins.raycastTarget = false;
            EstiloUI.Colocar(ins.rectTransform, new Vector2(1f, 0f), new Vector2(8f, -12f), new Vector2(76f, 44f));
            c.cantidad = EstiloUI.Texto(ins.transform, "Texto", 30f, TextAlignmentOptions.Center, EstiloUI.ColorTexto, 18f);
            c.cantidad.textWrappingMode = TextWrappingModes.NoWrap;
            EstiloUI.Estirar(c.cantidad.rectTransform, 2f);
            c.insignia = ins.gameObject;

            casillas.Add(c);
        }

        // Globo con el nombre del elemento tocado
        var g = EstiloUI.Imagen(raizInventario, "Globo", new Color(0.10f, 0.11f, 0.13f, 0.94f), 28f);
        g.raycastTarget = false;
        EstiloUI.Colocar(g.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, AltoInv + 14f), new Vector2(460f, 64f));
        globo = g.gameObject.AddComponent<CanvasGroup>();
        globo.alpha = 0f;
        globo.blocksRaycasts = false;
        textoGlobo = EstiloUI.Texto(g.transform, "Texto", 32f, TextAlignmentOptions.Center, EstiloUI.ColorTexto, 22f);
        textoGlobo.textWrappingMode = TextWrappingModes.NoWrap;
        EstiloUI.Estirar(textoGlobo.rectTransform, 10f);
    }

    // ---------- Inventario rápido ----------

    void RefrescarInventario()
    {
        var j = EstadoJuego.Instance;
        if (j == null || casillas.Count == 0) return;

        var lista = Inventario.Rapido(j);
        for (int i = 0; i < casillas.Count; i++)
        {
            var c = casillas[i];
            c.ocupada = i < lista.Count;
            if (!c.ocupada)
            {
                c.icono.enabled = false;
                c.insignia.SetActive(false);
                c.anillo.enabled = false;
                c.estrella.enabled = false;
                c.fondo.color = new Color(EstiloUI.Ranura.r, EstiloUI.Ranura.g, EstiloUI.Ranura.b, 0.45f);
                continue;
            }

            c.item = lista[i];
            c.fondo.color = EstiloUI.Ranura;
            var sprite = Inventario.Icono(c.item);
            c.icono.sprite = sprite;
            c.icono.enabled = sprite != null;
            c.icono.color = Color.white;
            c.insignia.SetActive(true);
            c.cantidad.text = "x" + Inventario.Cantidad(j, c.item);
            c.estrella.enabled = c.item == ItemInv.SemillaLegendaria;
            bool elegida = Inventario.EsCultivo(c.item, out Cultivo cultivo) && Inventario.EsSemilla(c.item)
                           && j.CultivoSeleccionado == cultivo;
            c.anillo.enabled = elegida;
        }

        if (botonHeno != null) botonHeno.insignia.text = j.Heno.ToString();
    }

    void TocarCasilla(int indice)
    {
        var j = EstadoJuego.Instance;
        if (j == null || indice >= casillas.Count) return;
        var c = casillas[indice];
        if (!c.ocupada) return;

        if (Inventario.EsSemilla(c.item) && Inventario.EsCultivo(c.item, out Cultivo cultivo))
        {
            j.SeleccionarCultivo(cultivo);
            MostrarGlobo(indice, Inventario.Nombre(c.item) + " · para sembrar");
        }
        else MostrarGlobo(indice, Inventario.Nombre(c.item) + ": " + Inventario.Cantidad(j, c.item));
    }

    void MostrarGlobo(int indice, string texto)
    {
        textoGlobo.text = texto;
        var rt = (RectTransform)globo.transform;
        float ancho = Mathf.Clamp(textoGlobo.GetPreferredValues(texto, 2000f, 60f).x + 50f, 220f, 900f);
        rt.sizeDelta = new Vector2(ancho, 64f);
        float centroCasilla = -AnchoInv / 2f + 22f + indice * (CasillaInv + EspacioInv) + CasillaInv / 2f;
        float limite = Mathf.Max(0f, (seguro.rect.width / Mathf.Max(0.1f, escalaInv) - ancho) / 2f - 20f);
        rt.anchoredPosition = new Vector2(Mathf.Clamp(centroCasilla, -limite, limite), AltoInv + 14f);
        globo.alpha = 1f;
        ocultarGlobo = Time.unscaledTime + 1.8f;
    }

    // ---------- Aviso de pedido nuevo ----------

    void MostrarAvisoPedido(PedidosCaja caja)
    {
        cajaAviso = caja;
        textoAvisoRecompensa.text = "+" + caja.Recompensa();
        if (rutinaAviso != null) StopCoroutine(rutinaAviso);
        rutinaAviso = StartCoroutine(RutinaAviso());
    }

    IEnumerator RutinaAviso()
    {
        var rt = (RectTransform)aviso.transform;
        aviso.gameObject.SetActive(true);
        aviso.blocksRaycasts = true;
        aviso.interactable = true;
        AudioJuego.Ui(AudioJuego.Aviso);

        Vector2 destino = new Vector2(0f, -(ArribaBarra + AltoBarra * escalaBarra + 22f));
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
        {
            float k = 1f - (1f - t) * (1f - t);
            aviso.alpha = k;
            rt.anchoredPosition = destino + new Vector2(0f, 30f * (1f - k));
            yield return null;
        }
        aviso.alpha = 1f;
        rt.anchoredPosition = destino;

        yield return new WaitForSecondsRealtime(5f);

        aviso.blocksRaycasts = false;
        aviso.interactable = false;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
        {
            aviso.alpha = 1f - t;
            yield return null;
        }
        aviso.alpha = 0f;
        aviso.gameObject.SetActive(false);
        rutinaAviso = null;
    }

    void AbrirPedido()
    {
        if (rutinaAviso != null) StopCoroutine(rutinaAviso);
        rutinaAviso = null;
        aviso.alpha = 0f;
        aviso.blocksRaycasts = false;
        aviso.gameObject.SetActive(false);

        var caja = cajaAviso != null ? cajaAviso : PedidosCaja.Instance;
        if (caja != null) caja.Tocar();
    }

    // ---------- Actualización ----------

    void Update()
    {
        AjustarZonaSegura();
        Ajustar();
        QuitarMensajePellizco();

        // El HUD nuevo aparece y desaparece igual que el antiguo (el tutorial lo muestra al conseguir la llave).
        if (hudViejo != null)
        {
            grupo.alpha = hudViejo.alpha;
            grupo.interactable = hudViejo.interactable && hudViejo.alpha > 0.5f;
            grupo.blocksRaycasts = hudViejo.blocksRaycasts && hudViejo.alpha > 0.01f;
        }

        if (globo != null && globo.alpha > 0f && Time.unscaledTime > ocultarGlobo)
            globo.alpha = Mathf.MoveTowards(globo.alpha, 0f, Time.unscaledDeltaTime * 4f);

        if (pulsoMonedas > 0f)
        {
            pulsoMonedas = Mathf.Max(0f, pulsoMonedas - Time.unscaledDeltaTime * 3f);
            pastillaMonedas.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(pulsoMonedas * Mathf.PI));
        }

        if (fondoMensaje != null && mensajeEscaneo != null)
        {
            bool ver = mensajeEscaneo.isActiveAndEnabled && !string.IsNullOrEmpty(mensajeEscaneo.text);
            if (fondoMensaje.gameObject.activeSelf != ver) fondoMensaje.gameObject.SetActive(ver);
            if (ver)
            {
                Vector2 pref = mensajeEscaneo.GetPreferredValues(mensajeEscaneo.text, mensajeEscaneo.rectTransform.rect.width, 0f);
                var rt = fondoMensaje.rectTransform;
                rt.sizeDelta = new Vector2(Mathf.Min(pref.x, mensajeEscaneo.rectTransform.rect.width) + 70f, pref.y + 44f);
            }
        }

        if (Time.unscaledTime >= proximoRefresco)
        {
            proximoRefresco = Time.unscaledTime + 0.25f;
            Refrescar();
        }

        if (Time.unscaledTime >= proximoEstilo)
        {
            proximoEstilo = Time.unscaledTime + 1f;
            EstiloUI.Restilizar(transform);
        }
    }

    void Refrescar()
    {
        var j = EstadoJuego.Instance;
        if (j != null)
        {
            if (monedasRetenidas > 0 && Time.unscaledTime > limiteRetencion) monedasRetenidas = 0;
            int mostrar = Mathf.Max(0, j.Monedas - monedasRetenidas);
            if (mostrar != ultimasMonedas)
            {
                if (ultimasMonedas >= 0) pulsoMonedas = 1f;
                ultimasMonedas = mostrar;
                textoMonedas.text = mostrar.ToString();
            }
            textoAgua.text = j.Agua + "/" + j.AguaMax;

            bool bonus = j.BonusActivo;
            if (chipBonus.gameObject.activeSelf != bonus) chipBonus.gameObject.SetActive(bonus);
            if (bonus)
            {
                int s = Mathf.CeilToInt(j.SegundosRestantesBonus);
                textoBonus.text = $"x2 {EstadoJuego.NombreProducto(j.ProductoBonus)}  {s / 60}:{s % 60:00}";
            }
        }

        if (horaVieja != null) textoHora.text = horaVieja.text;
        if (HoraVirtual.Instance != null && iconoHora != null)
        {
            var hv = HoraVirtual.Instance;
            var s = hv.EsNoche && luna != null ? luna : hv.EsAtardecer ? atardecer : sol;
            if (s != null && iconoHora.sprite != s) iconoHora.sprite = s;
        }

        // Botones laterales: imitan a los antiguos y se reparten centrados en vertical.
        Visible(botonHeno, tiendaVieja != null && tiendaVieja.gameObject.activeSelf);
        Visible(botonTienda, tiendaVieja != null && tiendaVieja.gameObject.activeSelf);
        Visible(botonFoto, ControladorGranja.GranjaColocada);
        Visible(botonReubicar, reubicarVieja != null && reubicarVieja.gameObject.activeSelf);

        int visibles = 0;
        foreach (var b in lateral) if (b.raiz.gameObject.activeSelf) visibles++;
        float y = (visibles - 1) * PasoBoton / 2f + 70f;
        foreach (var b in lateral)
        {
            if (!b.raiz.gameObject.activeSelf) continue;
            b.raiz.anchoredPosition = new Vector2(-Margen + 20f, y);
            y -= PasoBoton;
        }
    }

    // ---------- Monedas de una entrega ----------

    // Al entregar, el contador no sube de golpe: espera a que lleguen las monedas del efecto.
    public void RetenerMonedas(int cantidad)
    {
        monedasRetenidas += Mathf.Max(0, cantidad);
        limiteRetencion = Time.unscaledTime + 45f;   // por si la caja nunca llega a irse
        Refrescar();
    }

    public void LiberarMonedas(int cantidad)
    {
        monedasRetenidas = cantidad == int.MaxValue ? 0 : Mathf.Max(0, monedasRetenidas - cantidad);
        Refrescar();
    }

    public void PulsoMonedas() { pulsoMonedas = 1f; }

    static void Visible(BotonLateral b, bool ver)
    {
        if (b != null && b.raiz.gameObject.activeSelf != ver) b.raiz.gameObject.SetActive(ver);
    }

    // ---------- Estilo de lo que ya estaba en la escena ----------

    // Panel de Cholin (los mensajes del tutorial): avatar a la izquierda y su mensaje al lado, sobre el inventario.
    void EstilizarCholin(Transform canvas)
    {
        var panel = Buscar(canvas, "PanelPista");
        if (panel == null) return;
        var rt = (RectTransform)panel;
        var img = panel.GetComponent<Image>();
        if (img != null)
        {
            img.color = new Color(EstiloUI.Panel.r, EstiloUI.Panel.g, EstiloUI.Panel.b, 0.94f);
            EstiloUI.Redondear(img, 44f);
            img.raycastTarget = false;
        }

        // Dentro de la zona segura de abajo, encima del inventario.
        panelCholin = rt;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(AnchoInv, AltoCholin);
        ultimoAncho = -1f;   // Ajustar() lo coloca encima del inventario con la escala de la pantalla

        var avatar = EstiloUI.Icono(panel, "Avatar", EstiloUI.Icono("cholin"), 150f);
        EstiloUI.Colocar(avatar.rectTransform, new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(150f, 150f));
        avatar.transform.SetAsFirstSibling();

        var nombre = EstiloUI.Texto(panel, "Nombre", 38f, TextAlignmentOptions.TopLeft, EstiloUI.Acento);
        nombre.text = "Cholin";
        var nr = nombre.rectTransform;
        nr.anchorMin = new Vector2(0f, 1f); nr.anchorMax = new Vector2(1f, 1f); nr.pivot = new Vector2(0f, 1f);
        nr.anchoredPosition = new Vector2(200f, -22f);
        nr.sizeDelta = new Vector2(-230f, 50f);

        var texto = Componente<TMP_Text>(panel, "TextoPista");
        if (texto != null)
        {
            EstiloUI.AplicarFuente(texto);
            var tr = texto.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(200f, 20f);
            tr.offsetMax = new Vector2(-30f, -70f);
            texto.alignment = TextAlignmentOptions.TopLeft;
            texto.color = EstiloUI.ColorTexto;
            texto.enableAutoSizing = true;
            texto.fontSizeMax = 38f;
            texto.fontSizeMin = 24f;
        }
    }

    // ---------- Pantallas de cualquier tamaño ----------

    // El Canvas mide 1080 de ancho solo en pantallas 9:16. En teléfonos más alargados o angostos queda menos ancho,
    // así que la barra de arriba, el inventario y el panel de Cholin se encogen lo justo para no tocar los bordes.
    void Ajustar()
    {
        float ancho = seguro.rect.width;
        if (ancho <= 0f || Mathf.Abs(ancho - ultimoAncho) < 0.5f) return;
        ultimoAncho = ancho;

        escalaBarra = Mathf.Min(1f, (ancho - 2f * MargenPantalla) / AnchoBarra);
        barraSuperior.localScale = Vector3.one * escalaBarra;

        escalaInv = Mathf.Min(1f, (ancho - 2f * MargenPantalla) / AnchoInv);
        raizInventario.localScale = Vector3.one * escalaInv;

        if (panelCholin != null)
        {
            panelCholin.localScale = Vector3.one * escalaInv;
            panelCholin.anchoredPosition = new Vector2(0f, SeguroAbajoEnCanvas() + AbajoInv + (AltoInv + 22f) * escalaInv);
        }

        float bajoBarra = ArribaBarra + AltoBarra * escalaBarra;
        if (aviso != null && rutinaAviso == null)
            ((RectTransform)aviso.transform).anchoredPosition = new Vector2(0f, -(bajoBarra + 22f));
        if (chipBonus != null)
            chipBonus.anchoredPosition = new Vector2(MargenPantalla, -(bajoBarra + 130f));
    }

    // "Pellizca para cambiar el tamaño..." solo hace falta durante el tutorial (hasta retirar el heno).
    void QuitarMensajePellizco()
    {
        if (mensajeEscaneo == null || !ControladorGranja.GranjaColocada) return;
        var m = MisionController.Instance;
        if (m == null || !m.SolarLibre) return;
        if (mensajeEscaneo.text.StartsWith("Pellizca")) mensajeEscaneo.text = "";
    }

    // Altura (en unidades del Canvas) que ocupa la zona no segura de abajo (barra de gestos del teléfono).
    float SeguroAbajoEnCanvas()
    {
        var c = GetComponent<Canvas>();
        float escala = c != null && c.scaleFactor > 0f ? c.scaleFactor : 1f;
        return Screen.safeArea.yMin / escala;
    }

    void EstilizarVentanasDeEscena(Transform canvas)
    {
        foreach (var nombre in new[] { "PanelPausa", "PanelNota", "PanelAviso", "PanelSeguimiento", "PanelTienda" })
        {
            var t = Buscar(canvas, nombre);
            if (t == null) continue;
            var img = t.GetComponent<Image>();
            if (img != null)
            {
                img.color = EstiloUI.Panel;
                EstiloUI.Redondear(img, 44f);
            }
            if (nombre != "PanelSeguimiento") EstiloUI.PonerSombra((RectTransform)t, 30f, 14f, 0.55f).gameObject.SetActive(true);
            foreach (var texto in t.GetComponentsInChildren<TMP_Text>(true))
            {
                EstiloUI.AplicarFuente(texto);
                if (texto.GetComponentInParent<Button>() == null) texto.color = EstiloUI.ColorTexto;
            }
        }

        // Botones de una sola acción: dorados.
        foreach (var nombre in new[] { "BotonCerrarNota", "BotonAceptar" })
        {
            var b = Componente<Button>(canvas, nombre);
            if (b == null) continue;
            var img = b.GetComponent<Image>();
            if (img != null) { img.color = EstiloUI.Acento; EstiloUI.Redondear(img, 30f); }
            foreach (var t in b.GetComponentsInChildren<TMP_Text>(true)) t.color = EstiloUI.ColorTextoAcento;
            EstiloUI.Pulsable(b);
        }
        var cerrarTienda = Buscar(canvas, "PanelTienda");
        if (cerrarTienda != null)
        {
            var b = Componente<Button>(cerrarTienda, "BotonCerrar");
            if (b != null)
            {
                var img = b.GetComponent<Image>();
                if (img != null) { img.color = EstiloUI.ColorBoton; EstiloUI.Redondear(img, 30f); }
                foreach (var t in b.GetComponentsInChildren<TMP_Text>(true)) t.color = EstiloUI.ColorTexto;
            }
        }

        // Las sombras de los paneles deben aparecer y desaparecer con ellos.
        foreach (var nombre in new[] { "PanelPausa", "PanelNota", "PanelAviso", "PanelTienda" })
        {
            var panel = Buscar(canvas, nombre);
            var sombra = Buscar(canvas, nombre + "_Sombra");
            if (panel != null && sombra != null)
            {
                var seguir = sombra.gameObject.AddComponent<SeguirVisibilidad>();
                seguir.objetivo = (RectTransform)panel;
            }
        }
    }

    // Mensaje de escaneo ("Mueve el celular..."): con una pastilla oscura detrás para que se lea sobre cualquier fondo.
    void EstilizarMensaje()
    {
        if (mensajeEscaneo == null) return;
        EstiloUI.AplicarFuente(mensajeEscaneo);
        mensajeEscaneo.color = EstiloUI.ColorTexto;
        mensajeEscaneo.fontSize = Mathf.Min(mensajeEscaneo.fontSize, 44f);
        mensajeEscaneo.alignment = TextAlignmentOptions.Center;

        var rt = EstiloUI.Hijo("FondoMensaje", mensajeEscaneo.transform.parent);
        rt.SetSiblingIndex(mensajeEscaneo.transform.GetSiblingIndex());
        var m = mensajeEscaneo.rectTransform;
        rt.anchorMin = m.anchorMin; rt.anchorMax = m.anchorMax; rt.pivot = new Vector2(0.5f, 0.5f);
        // Centro del texto
        rt.anchoredPosition = m.anchoredPosition + new Vector2((0.5f - m.pivot.x) * m.sizeDelta.x, (0.5f - m.pivot.y) * m.sizeDelta.y);
        fondoMensaje = rt.gameObject.AddComponent<Image>();
        fondoMensaje.color = new Color(EstiloUI.Panel.r, EstiloUI.Panel.g, EstiloUI.Panel.b, 0.82f);
        EstiloUI.Redondear(fondoMensaje, 36f);
        fondoMensaje.raycastTarget = false;
    }

    // ---------- Foto ----------

    bool fotografiando;

    void TomarFoto()
    {
        if (!fotografiando) StartCoroutine(RutinaFoto());
    }

    IEnumerator RutinaFoto()
    {
        fotografiando = true;

        // La foto sale sin la interfaz: solo la granja y lo que ve la cámara.
        var ocultos = new List<Canvas>();
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (c.isRootCanvas && c.enabled && c.renderMode != RenderMode.WorldSpace) { c.enabled = false; ocultos.Add(c); }

        yield return new WaitForEndOfFrame();
        Texture2D foto = ScreenCapture.CaptureScreenshotAsTexture();
        foreach (var c in ocultos) if (c != null) c.enabled = true;

        AudioJuego.Ui(AudioJuego.Foto);
        Ajustes.Vibrar(Haptica.Tipo.Media);
        StartCoroutine(Destello());
        StartCoroutine(Miniatura(foto));

        yield return null;
        byte[] datos = foto.EncodeToJPG(92);
        string nombre = "Chacra_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".jpg";
        bool enGaleria = Galeria.Guardar(datos, nombre, out string ruta);

        var tutorial = TutorialController.Instance;
        if (tutorial != null)
            tutorial.Avisar(enGaleria ? "¡Foto guardada en tu galería!"
                                      : ruta != null ? "Foto guardada en la carpeta del juego." : "No pude guardar la foto.", 3f);
        fotografiando = false;
    }

    // Destello blanco de cámara.
    IEnumerator Destello()
    {
        var img = EstiloUI.Imagen(transform, "Destello", Color.white);
        EstiloUI.Estirar(img.rectTransform);
        img.raycastTarget = false;
        img.transform.SetAsLastSibling();
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.45f)
        {
            img.color = new Color(1f, 1f, 1f, 0.9f * (1f - t) * (1f - t));
            yield return null;
        }
        Destroy(img.gameObject);
    }

    // La foto aparece como una tarjeta que se encoge hacia la esquina y luego se va.
    IEnumerator Miniatura(Texture2D foto)
    {
        var marco = EstiloUI.Imagen(transform, "FotoTomada", Color.white, 26f);
        marco.raycastTarget = false;
        var rt = marco.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.SetAsLastSibling();
        var sombra = EstiloUI.PonerSombra(rt, 24f, 10f, 0.5f);

        var imagen = EstiloUI.Hijo("Imagen", rt).gameObject.AddComponent<RawImage>();
        imagen.texture = foto;
        imagen.raycastTarget = false;
        EstiloUI.Estirar(imagen.rectTransform, 14f);

        var area = ((RectTransform)transform).rect;
        float aspecto = foto.height > 0 ? (float)foto.width / foto.height : 0.5f;
        Vector2 grande = new Vector2(area.width * 0.8f, area.width * 0.8f / aspecto) + new Vector2(28f, 28f);
        Vector2 chico = grande * 0.28f;
        Vector2 inicio = Vector2.zero;
        Vector2 fin = new Vector2(-area.width / 2f + chico.x / 2f + 50f, -area.height / 2f + chico.y / 2f + 480f);

        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
        {
            float k = 1f - (1f - t) * (1f - t);
            rt.sizeDelta = grande * Mathf.Lerp(0.85f, 1f, k);
            rt.anchoredPosition = inicio;
            rt.localRotation = Quaternion.identity;
            Sincronizar(sombra.rectTransform, rt);
            yield return null;
        }
        yield return new WaitForSecondsRealtime(0.35f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.45f)
        {
            float k = t * t * (3f - 2f * t);
            rt.sizeDelta = Vector2.Lerp(grande, chico, k);
            rt.anchoredPosition = Vector2.Lerp(inicio, fin, k);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 6f, k));
            Sincronizar(sombra.rectTransform, rt);
            yield return null;
        }
        yield return new WaitForSecondsRealtime(1.6f);
        var grupoFoto = marco.gameObject.AddComponent<CanvasGroup>();
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.4f)
        {
            grupoFoto.alpha = 1f - t;
            sombra.color = new Color(0f, 0f, 0f, 0.5f * (1f - t));
            yield return null;
        }
        Destroy(sombra.gameObject);
        Destroy(marco.gameObject);
        Destroy(foto);
    }

    static void Sincronizar(RectTransform sombra, RectTransform objetivo)
    {
        sombra.anchoredPosition = objetivo.anchoredPosition + new Vector2(0f, -10f);
        sombra.sizeDelta = objetivo.sizeDelta + new Vector2(48f, 48f);
        sombra.localRotation = objetivo.localRotation;
    }
}

// La sombra de un panel de la escena se muestra solo cuando el panel está visible.
public class SeguirVisibilidad : MonoBehaviour
{
    public RectTransform objetivo;
    Image img;

    void Awake() { img = GetComponent<Image>(); }

    void LateUpdate()
    {
        if (objetivo == null || img == null) return;
        bool ver = objetivo.gameObject.activeInHierarchy;
        if (img.enabled != ver) img.enabled = ver;
        if (!ver) return;
        var rt = (RectTransform)transform;
        rt.anchorMin = objetivo.anchorMin;
        rt.anchorMax = objetivo.anchorMax;
        rt.pivot = objetivo.pivot;
        rt.anchoredPosition = objetivo.anchoredPosition + new Vector2(0f, -14f);
        rt.sizeDelta = objetivo.sizeDelta + new Vector2(60f, 60f);
        // Siempre justo detrás del panel.
        int i = objetivo.GetSiblingIndex();
        if (rt.GetSiblingIndex() != i - 1) rt.SetSiblingIndex(Mathf.Max(0, i));
    }
}

// El círculo interior de un botón lateral recibe el toque; el rebote lo hace su padre (el anillo).
public class ReenviarRebote : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler,
    UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
{
    Rebote padre;
    void Awake() { padre = transform.parent != null ? transform.parent.GetComponent<Rebote>() : null; }
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { if (padre != null) padre.OnPointerDown(e); }
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { if (padre != null) padre.OnPointerUp(e); }
    public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { if (padre != null) padre.OnPointerExit(e); }
}

// Guarda imágenes en la galería del teléfono (Android: carpeta Imágenes/La Chacra de Cholin).
public static class Galeria
{
    public static bool Guardar(byte[] datos, string nombre, out string ruta)
    {
        ruta = null;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (GuardarAndroid(datos, nombre)) { ruta = "galeria"; return true; }
#endif
        try
        {
            string carpeta = System.IO.Path.Combine(Application.persistentDataPath, "Fotos");
            System.IO.Directory.CreateDirectory(carpeta);
            ruta = System.IO.Path.Combine(carpeta, nombre);
            System.IO.File.WriteAllBytes(ruta, datos);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Foto] No se pudo guardar: " + e.Message);
            ruta = null;
        }
        return false;
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static bool GuardarAndroid(byte[] datos, string nombre)
    {
        try
        {
            int sdk;
            using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
            if (sdk < 29) return false;   // en Android 9 o anterior haría falta permiso de almacenamiento

            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var actividad = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var resolver = actividad.Call<AndroidJavaObject>("getContentResolver"))
            using (var valores = new AndroidJavaObject("android.content.ContentValues"))
            using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            {
                valores.Call("put", "_display_name", nombre);
                valores.Call("put", "mime_type", "image/jpeg");
                valores.Call("put", "relative_path", "Pictures/La Chacra de Cholin");
                using (var uri = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
                using (var item = resolver.Call<AndroidJavaObject>("insert", uri, valores))
                {
                    if (item == null) return false;
                    using (var salida = resolver.Call<AndroidJavaObject>("openOutputStream", item))
                    {
                        var bytes = new sbyte[datos.Length];
                        System.Buffer.BlockCopy(datos, 0, bytes, 0, datos.Length);
                        salida.Call("write", bytes);
                        salida.Call("flush");
                        salida.Call("close");
                    }
                }
            }
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Foto] Galería: " + e.Message);
            return false;
        }
    }
#endif
}
