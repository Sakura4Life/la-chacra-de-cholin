using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Aspecto común de toda la interfaz: paleta, fuente, formas redondeadas, íconos y piezas básicas
// (textos, botones, ventanas). Las formas redondeadas se dibujan por código al arrancar, así que no hay
// que importar imágenes para ellas. Los íconos y la fuente salen de Assets/Resources/UI.
public static class EstiloUI
{
    // ---------- Paleta ----------
    public static readonly Color Panel = new Color32(0x24, 0x28, 0x2F, 0xF2);       // fondo de ventanas
    public static readonly Color Pastilla = new Color32(0x2A, 0x2E, 0x35, 0xE6);    // HUD
    public static readonly Color Fila = new Color32(0x34, 0x39, 0x42, 0xFF);        // filas dentro de ventanas
    public static readonly Color Ranura = new Color32(0x3A, 0x3F, 0x49, 0xFF);      // casillas del inventario
    public static readonly Color ColorBoton = new Color32(0x47, 0x4D, 0x58, 0xFF);       // botón normal
    public static readonly Color Acento = new Color32(0xF6, 0xB7, 0x3C, 0xFF);      // dorado (botón principal, elegido)
    public static readonly Color ColorTextoAcento = new Color32(0x2B, 0x1D, 0x06, 0xFF);
    public static readonly Color ColorTexto = new Color32(0xF6, 0xF3, 0xEE, 0xFF);
    public static readonly Color ColorTextoSuave = new Color32(0xB4, 0xBA, 0xC4, 0xFF);
    public static readonly Color Verde = new Color32(0x7D, 0xD3, 0x8C, 0xFF);
    public static readonly Color Azul = new Color32(0x7C, 0xC6, 0xF2, 0xFF);
    public static readonly Color Paja = new Color32(0xE8, 0xC4, 0x68, 0xFF);
    public static readonly Color Peligro = new Color32(0xD9, 0x5B, 0x4B, 0xFF);
    public static readonly Color Velo = new Color(0f, 0f, 0f, 0.55f);

    // ---------- Fuente ----------
    static TMP_FontAsset fuente;
    static bool fuenteBuscada;

    // Fredoka (letra redondeada, licencia OFL). Se crea en tiempo de ejecución a partir del .ttf de Resources.
    public static TMP_FontAsset Fuente
    {
        get
        {
            if (fuente != null || fuenteBuscada) return fuente;
            fuenteBuscada = true;
            var ttf = Resources.Load<Font>("UI/Fuentes/Fredoka-SemiBold");
            if (ttf == null) return null;
            fuente = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                                                   AtlasPopulationMode.Dynamic, true);
            if (fuente == null) return null;
            fuente.name = "Fredoka";
            // Para los caracteres que Fredoka no trae (flechas, símbolos) se usa la fuente por defecto.
            var defecto = TMP_Settings.defaultFontAsset;
            if (defecto != null) fuente.fallbackFontAssetTable = new List<TMP_FontAsset> { defecto };
            return fuente;
        }
    }

    public static void AplicarFuente(TMP_Text t)
    {
        var f = Fuente;
        if (f != null && t != null && t.font != f) t.font = f;
    }

    // ---------- Formas ----------
    const int RadioTextura = 48;   // radio de las esquinas dibujadas en la textura (px)
    static Sprite redondeado, circulo, contorno, sombra;

    // Rectángulo redondeado blanco, en 9 partes (se estira sin deformar las esquinas).
    public static Sprite Redondeado => redondeado != null ? redondeado : (redondeado = CrearRedondeado(false));
    // Solo el borde del rectángulo redondeado (para marcar la casilla elegida).
    public static Sprite Contorno => contorno != null ? contorno : (contorno = CrearRedondeado(true));
    public static Sprite Circulo => circulo != null ? circulo : (circulo = CrearCirculo());
    // Sombra suave para poner detrás de paneles y botones.
    public static Sprite Sombra => sombra != null ? sombra : (sombra = CrearSombra());

    static Sprite CrearRedondeado(bool soloBorde)
    {
        int n = RadioTextura * 2 + 8;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        float r = RadioTextura, grosor = 6f;
        float min = r, max = n - r;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, min, max), cy = Mathf.Clamp(y + 0.5f, min, max);
                float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                float a = Mathf.Clamp01(r - d + 0.5f);
                if (soloBorde) a *= Mathf.Clamp01(d - (r - grosor) + 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        float b = RadioTextura + 1;
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                             new Vector4(b, b, b, b));
    }

    static Sprite CrearCirculo()
    {
        int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        var px = new Color32[n * n];
        float r = n / 2f - 1f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d + 0.5f) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite CrearSombra()
    {
        int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        float borde = 40f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(borde - (x + 0.5f), (x + 0.5f) - (n - borde)));
                float dy = Mathf.Max(0f, Mathf.Max(borde - (y + 0.5f), (y + 0.5f) - (n - borde)));
                float d = Mathf.Sqrt(dx * dx + dy * dy) / borde;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                px[y * n + x] = new Color32(0, 0, 0, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                             new Vector4(borde, borde, borde, borde));
    }

    // Pone la forma redondeada a una imagen con el radio pedido (en unidades del Canvas).
    public static void Redondear(Image img, float radio, bool soloBorde = false)
    {
        if (img == null) return;
        img.sprite = soloBorde ? Contorno : Redondeado;
        img.type = Image.Type.Sliced;
        img.fillCenter = true;
        img.pixelsPerUnitMultiplier = Mathf.Max(0.01f, (RadioTextura + 1) / Mathf.Max(1f, radio));
    }

    // ---------- Íconos ----------
    static readonly Dictionary<string, Sprite> iconos = new Dictionary<string, Sprite>();

    // Íconos de la interfaz (Resources/UI/Iconos) y de los productos (Resources/UI/Items).
    public static Sprite Icono(string nombre) { return Cargar("UI/Iconos/" + nombre); }
    public static Sprite Item(string nombre) { return Cargar("UI/Items/" + nombre); }

    static Sprite Cargar(string ruta)
    {
        if (iconos.TryGetValue(ruta, out Sprite s)) return s;
        s = Resources.Load<Sprite>(ruta);
        if (s == null)
        {
            var tex = Resources.Load<Texture2D>(ruta);
            if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        iconos[ruta] = s;
        return s;
    }

    // ---------- Piezas ----------

    public static RectTransform Hijo(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.layer = padre != null ? padre.gameObject.layer : 5;
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    public static void Estirar(RectTransform rt, float margen = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margen, margen);
        rt.offsetMax = new Vector2(-margen, -margen);
    }

    // Coloca un rectángulo con ancla y pivote en el mismo punto (0..1) del padre.
    public static void Colocar(RectTransform rt, Vector2 ancla, Vector2 posicion, Vector2 tamano)
    {
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = ancla;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamano;
    }

    public static Image Imagen(Transform padre, string nombre, Color color, float radio = 0f)
    {
        var rt = Hijo(nombre, padre);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        if (radio > 0f) Redondear(img, radio);
        return img;
    }

    public static Image Icono(Transform padre, string nombre, Sprite sprite, float tamano)
    {
        var rt = Hijo(nombre, padre);
        rt.sizeDelta = new Vector2(tamano, tamano);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        if (sprite == null) img.color = Color.clear;
        return img;
    }

    public static TMP_Text Texto(Transform padre, string nombre, float tamano, TextAlignmentOptions alineacion, Color color,
                                 float tamanoMin = 0f)
    {
        var rt = Hijo(nombre, padre);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        AplicarFuente(t);
        t.fontSize = tamano;
        t.alignment = alineacion;
        t.color = color;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        if (tamanoMin > 0f)
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = tamano;
            t.fontSizeMin = tamanoMin;
        }
        return t;
    }

    // Botón redondeado con texto centrado. Si 'principal', es dorado con letra oscura.
    public static Button Boton(Transform padre, string nombre, string texto, bool principal, UnityEngine.Events.UnityAction alPulsar,
                               out TMP_Text etiqueta, float radio = 30f, float tamanoTexto = 40f)
    {
        var img = Imagen(padre, nombre, principal ? Acento : ColorBoton, radio);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        Pulsable(b);
        etiqueta = Texto(img.transform, "Texto", tamanoTexto, TextAlignmentOptions.Center, principal ? ColorTextoAcento : ColorTexto,
                         tamanoTexto * 0.6f);
        Estirar(etiqueta.rectTransform, 8f);
        etiqueta.text = texto;
        if (alPulsar != null) b.onClick.AddListener(alPulsar);
        return b;
    }

    // Sombra suave detrás de un elemento (se añade como hermano anterior).
    public static Image PonerSombra(RectTransform objetivo, float expansion = 18f, float bajada = 8f, float opacidad = 0.45f)
    {
        var rt = Hijo(objetivo.name + "_Sombra", objetivo.parent);
        rt.SetSiblingIndex(objetivo.GetSiblingIndex());
        rt.anchorMin = objetivo.anchorMin;
        rt.anchorMax = objetivo.anchorMax;
        rt.pivot = objetivo.pivot;
        rt.anchoredPosition = objetivo.anchoredPosition + new Vector2(0f, -bajada);
        rt.sizeDelta = objetivo.sizeDelta + new Vector2(expansion * 2f, expansion * 2f);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Sombra;
        img.type = Image.Type.Sliced;
        img.color = new Color(0f, 0f, 0f, opacidad);
        img.raycastTarget = false;
        return img;
    }

    // Pequeño "rebote" al tocar: el botón se encoge un poco mientras se mantiene pulsado.
    public static void Pulsable(Button b)
    {
        if (b != null && b.GetComponent<Rebote>() == null) b.gameObject.AddComponent<Rebote>();
    }

    // Ventana modal centrada con velo oscuro detrás, título y botón Cerrar. Devuelve el panel; 'contenido' es la
    // zona libre entre el título y el botón.
    public static RectTransform Ventana(Transform canvas, string nombre, string titulo, Vector2 tamano,
                                        UnityEngine.Events.UnityAction alCerrar, out GameObject raiz,
                                        out RectTransform contenido, out TMP_Text textoTitulo)
    {
        var r = Hijo(nombre, canvas);
        Estirar(r);
        raiz = r.gameObject;

        var velo = Imagen(r, "Velo", Velo);
        Estirar(velo.rectTransform);
        var cerrarVelo = velo.gameObject.AddComponent<Button>();
        cerrarVelo.transition = Selectable.Transition.None;
        if (alCerrar != null) cerrarVelo.onClick.AddListener(alCerrar);

        var panel = Imagen(r, "Panel", Panel, 44f);
        Colocar(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, tamano);
        PonerSombra(panel.rectTransform, 30f, 14f, 0.55f);

        textoTitulo = Texto(panel.transform, "Titulo", 54f, TextAlignmentOptions.Center, ColorTexto);
        var rt = textoTitulo.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -34f);
        rt.sizeDelta = new Vector2(-80f, 80f);
        textoTitulo.text = titulo;

        var cerrar = Boton(panel.transform, "BotonCerrar", "Cerrar", false, alCerrar, out _);
        var rc = (RectTransform)cerrar.transform;
        rc.anchorMin = new Vector2(0.5f, 0f);
        rc.anchorMax = new Vector2(0.5f, 0f);
        rc.pivot = new Vector2(0.5f, 0f);
        rc.anchoredPosition = new Vector2(0f, 36f);
        rc.sizeDelta = new Vector2(360f, 110f);

        contenido = Hijo("Contenido", panel.transform);
        contenido.anchorMin = Vector2.zero;
        contenido.anchorMax = Vector2.one;
        contenido.offsetMin = new Vector2(40f, 170f);
        contenido.offsetMax = new Vector2(-40f, -130f);
        return panel.rectTransform;
    }

    // ---------- Estilo para la interfaz que ya existía ----------

    static readonly HashSet<int> revisadas = new HashSet<int>();

    // Recorre una parte de la interfaz y aplica la fuente y las esquinas redondeadas a lo que aún no las tiene.
    // Solo toca imágenes sin forma propia (rectángulos planos); los íconos y las imágenes ya redondeadas se respetan.
    public static void Restilizar(Transform raiz)
    {
        if (raiz == null) return;
        foreach (var t in raiz.GetComponentsInChildren<TextMeshProUGUI>(true)) AplicarFuente(t);

        foreach (var img in raiz.GetComponentsInChildren<Image>(true))
        {
            int id = img.GetInstanceID();
            if (revisadas.Contains(id)) continue;
            revisadas.Add(id);

            if (img.sprite != null && img.sprite.name != "UISprite" && img.sprite.name != "Background") continue;
            if (img.color.a < 0.05f) continue;                       // zonas invisibles que solo reciben toques
            if (img.preserveAspect) continue;                        // íconos
            var rt = img.rectTransform;
            bool pantallaCompleta = rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one
                                    && rt.offsetMin.sqrMagnitude < 1f && rt.offsetMax.sqrMagnitude < 1f
                                    && img.color.a < 0.85f;
            if (pantallaCompleta) continue;                            // velos que cubren toda la pantalla

            bool esBoton = img.GetComponent<Button>() != null;
            Redondear(img, esBoton ? 26f : 32f);
            if (esBoton) Pulsable(img.GetComponent<Button>());
        }
    }
}

// Encoge un poco el botón mientras se pulsa (respuesta táctil visual).
public class Rebote : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    Vector3 escalaBase = Vector3.one;
    float objetivo = 1f, actual = 1f;
    bool iniciado;

    void OnEnable()
    {
        if (!iniciado) { escalaBase = transform.localScale; iniciado = true; }
        actual = objetivo = 1f;
        transform.localScale = escalaBase;
    }

    public void OnPointerDown(PointerEventData e)
    {
        var b = GetComponent<Selectable>();
        if (b != null && !b.IsInteractable()) return;
        objetivo = 0.93f;
    }

    public void OnPointerUp(PointerEventData e) { objetivo = 1f; }
    public void OnPointerExit(PointerEventData e) { objetivo = 1f; }

    void Update()
    {
        if (Mathf.Approximately(actual, objetivo)) return;
        actual = Mathf.MoveTowards(actual, objetivo, Time.unscaledDeltaTime * 2.5f);
        transform.localScale = escalaBase * actual;
    }
}
