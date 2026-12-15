using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Celebración al entregar un pedido. Se dispara cuando la caja se va (después de su animación de salida de siempre):
//   destello dorado + onda en el suelo + lluvia de confeti y estrellas + "+N" que sube
//   + monedas que vuelan desde la caja hasta el contador de monedas (que sube a medida que llegan).
// Todo se dibuja en la interfaz (sobre la imagen de la cámara), así que no necesita materiales ni shaders extra.
public class EfectoEntrega : MonoBehaviour
{
    static EfectoEntrega instancia;

    RectTransform capa;      // donde se dibuja todo (encima del HUD)
    Canvas canvas;
    Sprite anillo, brillo;

    static readonly Color[] coloresConfeti =
    {
        new Color32(0xF6, 0xB7, 0x3C, 0xFF), new Color32(0xE8, 0x5D, 0x4A, 0xFF), new Color32(0x6F, 0xCF, 0x7C, 0xFF),
        new Color32(0x5B, 0xB6, 0xF0, 0xFF), new Color32(0xF2, 0x8C, 0xC8, 0xFF), new Color32(0xFF, 0xF4, 0xD6, 0xFF),
        new Color32(0xB3, 0x8C, 0xF2, 0xFF)
    };

    public static void Instalar(Canvas c)
    {
        if (instancia != null || c == null) return;
        instancia = c.gameObject.AddComponent<EfectoEntrega>();
        instancia.canvas = c;
    }

    void OnDestroy() { if (instancia == this) instancia = null; }

    // Lo llama la caja al irse. 'centro' es el centro de la caja en el mundo.
    public static void Reproducir(Vector3 centro, int monedas)
    {
        if (instancia == null)
        {
            // Sin interfaz no hay efecto, pero el contador no puede quedarse retenido.
            if (InterfazJuego.Instance != null) InterfazJuego.Instance.LiberarMonedas(int.MaxValue);
            return;
        }
        instancia.StartCoroutine(instancia.Celebrar(centro, monedas));
    }

    // ---------- Utilidades ----------

    void Preparar()
    {
        if (capa != null) return;
        capa = EstiloUI.Hijo("EfectosEntrega", canvas.transform);
        EstiloUI.Estirar(capa);
        // Encima de todo, también de las ventanas abiertas (ModalVentana); no recibe toques.
        var c = capa.gameObject.AddComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = 1000;
        anillo = CrearAnillo();
        brillo = CrearBrillo();
    }

    // Posición de un punto del mundo dentro de la capa (unidades del Canvas). false si queda detrás de la cámara.
    bool APantalla(Vector3 mundo, out Vector2 local)
    {
        local = Vector2.zero;
        var cam = Camera.main;
        if (cam == null) return false;
        Vector3 p = cam.WorldToScreenPoint(mundo);
        if (p.z <= 0f) return false;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(capa, p, null, out local);
    }

    Image Pieza(string nombre, Sprite sprite, Color color, Vector2 tamano)
    {
        var rt = EstiloUI.Hijo(nombre, capa);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = tamano;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // ---------- Celebración ----------

    IEnumerator Celebrar(Vector3 centro, int monedas)
    {
        Preparar();
        capa.SetAsLastSibling();

        // Sonido y vibración siempre, aunque la caja no se vea en pantalla.
        AudioJuego.Ui(AudioJuego.CompletarPedido);
        Ajustes.Vibrar(Haptica.Tipo.Celebracion);
#if UNITY_EDITOR
        Debug.Log("[Audio] Pedido completado: suena " + AudioJuego.CompletarPedido);
#endif

        if (!APantalla(centro, out Vector2 origen))
        {
            // La caja no está a la vista: solo se suman las monedas.
            if (InterfazJuego.Instance != null) InterfazJuego.Instance.LiberarMonedas(int.MaxValue);
            yield break;
        }

        StartCoroutine(Destello(centro));
        StartCoroutine(Onda(centro));
        StartCoroutine(Confeti(origen));
        StartCoroutine(Recompensa(centro, monedas));
        yield return new WaitForSecondsRealtime(0.25f);
        yield return StartCoroutine(Monedas(centro, monedas));
    }

    // Resplandor dorado que se abre y se apaga en la caja.
    IEnumerator Destello(Vector3 centro)
    {
        var img = Pieza("Destello", brillo, new Color(1f, 0.86f, 0.45f, 0f), Vector2.one * 100f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.55f)
        {
            if (APantalla(centro, out Vector2 p)) img.rectTransform.anchoredPosition = p;
            float k = 1f - (1f - t) * (1f - t);
            img.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(120f, 620f, k);
            img.color = new Color(1f, 0.86f, 0.45f, 0.9f * (1f - t));
            yield return null;
        }
        Destroy(img.gameObject);
    }

    // Dos ondas en el suelo (elipses aplastadas para que parezcan echadas sobre la granja).
    IEnumerator Onda(Vector3 centro)
    {
        var a = Pieza("Onda1", anillo, new Color(1f, 0.8f, 0.3f, 0f), Vector2.one * 80f);
        var b = Pieza("Onda2", anillo, new Color(1f, 1f, 1f, 0f), Vector2.one * 80f);
        for (float t = 0f; t < 1.35f; t += Time.unscaledDeltaTime)
        {
            if (APantalla(centro, out Vector2 p))
            {
                a.rectTransform.anchoredPosition = p + new Vector2(0f, -40f);
                b.rectTransform.anchoredPosition = p + new Vector2(0f, -40f);
            }
            float ka = Mathf.Clamp01(t / 0.9f), kb = Mathf.Clamp01((t - 0.25f) / 0.9f);
            Ajustar(a, ka, new Color(1f, 0.8f, 0.3f, 1f));
            Ajustar(b, kb, new Color(1f, 1f, 1f, 0.8f));
            yield return null;
        }
        Destroy(a.gameObject);
        Destroy(b.gameObject);
    }

    static void Ajustar(Image img, float k, Color c)
    {
        float e = 1f - (1f - k) * (1f - k) * (1f - k);
        float ancho = Mathf.Lerp(80f, 640f, e);
        img.rectTransform.sizeDelta = new Vector2(ancho, ancho * 0.42f);
        c.a *= k <= 0f ? 0f : (1f - k);
        img.color = c;
    }

    class Papel
    {
        public RectTransform rt; public Image img; public Vector2 vel; public float giro, giroVel, aleteo, vida, edad;
        public Vector2 tamano; public bool estrella;
    }

    // Lluvia de papelitos de colores que saltan de la caja y caen girando, con algunas estrellas.
    IEnumerator Confeti(Vector2 origen)
    {
        var lista = new List<Papel>();
        var estrella = EstiloUI.Icono("estrella");
        for (int i = 0; i < 64; i++)
        {
            bool esEstrella = i < 10 && estrella != null;
            var p = new Papel();
            p.estrella = esEstrella;
            p.tamano = esEstrella ? Vector2.one * Random.Range(34f, 58f) : new Vector2(Random.Range(14f, 22f), Random.Range(26f, 40f));
            Color c = esEstrella ? Color.white : coloresConfeti[Random.Range(0, coloresConfeti.Length)];
            p.img = Pieza("Confeti", esEstrella ? estrella : null, c, p.tamano);
            p.rt = p.img.rectTransform;
            p.rt.anchoredPosition = origen + Random.insideUnitCircle * 30f;
            float angulo = Random.Range(-62f, 62f) * Mathf.Deg2Rad;
            float rapidez = Random.Range(900f, 1650f) * (esEstrella ? 0.75f : 1f);
            p.vel = new Vector2(Mathf.Sin(angulo), Mathf.Cos(angulo)) * rapidez;
            p.giro = Random.Range(0f, 360f);
            p.giroVel = Random.Range(-540f, 540f);
            p.aleteo = Random.Range(6f, 14f);
            p.vida = Random.Range(1.5f, 2.3f);
            lista.Add(p);
        }

        while (lista.Count > 0)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = lista.Count - 1; i >= 0; i--)
            {
                var p = lista[i];
                p.edad += dt;
                if (p.edad >= p.vida)
                {
                    Destroy(p.rt.gameObject);
                    lista.RemoveAt(i);
                    continue;
                }
                // Gravedad, resistencia del aire y un vaivén lateral al caer.
                p.vel += new Vector2(0f, -2300f) * dt;
                p.vel *= 1f - Mathf.Min(1f, (p.estrella ? 2.2f : 2.8f) * dt);
                if (p.vel.y < 0f) p.vel.x += Mathf.Sin(p.edad * p.aleteo) * 220f * dt;
                p.rt.anchoredPosition += p.vel * dt;
                p.giro += p.giroVel * dt;
                p.rt.localRotation = Quaternion.Euler(0f, 0f, p.giro);
                // El papel "voltea": se ve más delgado y más ancho alternadamente.
                float voltear = p.estrella ? 1f : Mathf.Abs(Mathf.Cos(p.edad * p.aleteo));
                p.rt.localScale = new Vector3(Mathf.Max(0.15f, voltear), 1f, 1f) * (p.estrella ? 1f + 0.15f * Mathf.Sin(p.edad * 18f) : 1f);
                float resto = p.vida - p.edad;
                var c = p.img.color;
                c.a = Mathf.Clamp01(resto / 0.45f);
                p.img.color = c;
            }
            yield return null;
        }
    }

    // "+N" con una moneda, que aparece con un rebote, sube y se desvanece.
    IEnumerator Recompensa(Vector3 centro, int monedas)
    {
        var raiz = EstiloUI.Hijo("Recompensa", capa);
        raiz.anchorMin = raiz.anchorMax = raiz.pivot = new Vector2(0.5f, 0.5f);
        raiz.sizeDelta = new Vector2(360f, 120f);
        var grupo = raiz.gameObject.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = false;

        var icono = EstiloUI.Icono(raiz, "Moneda", EstiloUI.Icono("moneda"), 96f);
        EstiloUI.Colocar(icono.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(96f, 96f));
        var texto = EstiloUI.Texto(raiz, "Texto", 92f, TextAlignmentOptions.MidlineLeft, EstiloUI.Acento);
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.text = "+" + monedas;
        texto.outlineWidth = 0.22f;
        texto.outlineColor = new Color32(0x3A, 0x22, 0x05, 0xFF);
        var tr = texto.rectTransform;
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(108f, 0f); tr.offsetMax = Vector2.zero;
        // Centrar el conjunto según el ancho real del número.
        float ancho = 108f + texto.GetPreferredValues(texto.text).x;
        raiz.sizeDelta = new Vector2(ancho, 120f);

        float dur = 1.6f;
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
        {
            float k = t / dur;
            if (APantalla(centro, out Vector2 p)) raiz.anchoredPosition = p + new Vector2(0f, 120f + 220f * (1f - (1f - k) * (1f - k)));
            float pop = t < 0.35f ? EaseOutBack(t / 0.35f) : 1f;
            raiz.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, pop);
            grupo.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            yield return null;
        }
        Destroy(raiz.gameObject);
    }

    // Monedas que salen de la caja y vuelan en curva hasta el contador; cada una suma su parte al llegar.
    IEnumerator Monedas(Vector3 centro, int monedas)
    {
        var hud = InterfazJuego.Instance;
        int cantidad = Mathf.Clamp(monedas / 8 + 5, 6, 12);
        var sprite = EstiloUI.Icono("moneda");
        int volando = cantidad;
        int porMoneda = Mathf.Max(1, monedas / cantidad);
        int entregadas = 0;
        bool sonoLlegada = false;

        for (int i = 0; i < cantidad; i++)
        {
            int indice = i;
            bool ultima = i == cantidad - 1;
            int parte = ultima ? monedas - entregadas : Mathf.Min(porMoneda, monedas - entregadas);
            entregadas += parte;
            StartCoroutine(UnaMoneda(centro, sprite, () =>
            {
                volando--;
                if (hud != null)
                {
                    hud.LiberarMonedas(ultima ? int.MaxValue : parte);
                    hud.PulsoMonedas();
                }
                if (!sonoLlegada) { sonoLlegada = true; AudioJuego.Ui(AudioJuego.Comprar, 0.55f); }
            }));
            yield return new WaitForSecondsRealtime(0.06f);
        }

        float limite = Time.unscaledTime + 4f;
        while (volando > 0 && Time.unscaledTime < limite) yield return null;
        if (hud != null) hud.LiberarMonedas(int.MaxValue);
    }

    IEnumerator UnaMoneda(Vector3 centro, Sprite sprite, System.Action alLlegar)
    {
        var img = Pieza("MonedaVolando", sprite, Color.white, Vector2.one * 78f);
        img.preserveAspect = true;
        var rt = img.rectTransform;

        APantalla(centro, out Vector2 inicio);
        // Primero saltan un poco hacia afuera, luego vuelan en curva al contador.
        Vector2 salto = inicio + new Vector2(Random.Range(-170f, 170f), Random.Range(90f, 240f));
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.28f)
        {
            float k = 1f - (1f - t) * (1f - t);
            rt.anchoredPosition = Vector2.Lerp(inicio, salto, k);
            rt.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.1f, k);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 12f) * 12f);
            yield return null;
        }

        Vector2 destino = DestinoMonedas(salto);
        Vector2 control = (salto + destino) / 2f + new Vector2(Random.Range(-220f, 220f), 160f);
        float dur = Random.Range(0.5f, 0.68f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / dur)
        {
            destino = DestinoMonedas(destino);
            float k = t * t;   // acelera al acercarse
            Vector2 a = Vector2.Lerp(salto, control, k), b = Vector2.Lerp(control, destino, k);
            rt.anchoredPosition = Vector2.Lerp(a, b, k);
            rt.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.62f, k);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 360f, k));
            yield return null;
        }
        Destroy(img.gameObject);
        alLlegar?.Invoke();
    }

    Vector2 DestinoMonedas(Vector2 siNoHay)
    {
        var hud = InterfazJuego.Instance;
        var icono = hud != null ? hud.IconoMonedas : null;
        if (icono == null) return siNoHay;
        Vector3 pantalla = RectTransformUtility.WorldToScreenPoint(null, icono.position);
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(capa, pantalla, null, out Vector2 local) ? local : siNoHay;
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    // ---------- Texturas generadas ----------

    static Sprite CrearAnillo()
    {
        int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        float r = n / 2f - 4f, grosor = 14f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - (r - grosor / 2f)) / (grosor / 2f));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite CrearBrillo()
    {
        int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}
