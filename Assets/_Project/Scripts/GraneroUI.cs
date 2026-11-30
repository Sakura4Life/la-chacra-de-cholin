using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Almacén general (se abre al tocar el granero): todas las semillas, cosechas, productos y el heno.
// Empieza con el mismo orden que el inventario rápido; el jugador puede acomodarlo: toca un elemento y luego
// otro para cambiarlos de lugar. El orden se guarda con la partida.
public class GraneroUI : MonoBehaviour
{
    static GraneroUI instancia;

    const int Columnas = 4;
    const float Celda = 196f;
    const float Espacio = 18f;

    GameObject raiz;
    RectTransform rejilla;
    TMP_Text textoInfo, textoVacio;
    List<ItemInv> orden = new List<ItemInv>();
    int elegido = -1;

    class Celda_ { public Image fondo, icono, anillo, estrella; public TMP_Text cantidad; }
    readonly List<Celda_> celdas = new List<Celda_>();

    public static bool Abrir()
    {
        if (instancia == null)
        {
            var canvas = InterfazJuego.Instance != null ? InterfazJuego.Instance.transform : null;
            if (canvas == null) return false;
            instancia = canvas.gameObject.AddComponent<GraneroUI>();
            instancia.Construir(canvas);
        }
        instancia.Mostrar();
        return true;
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
        if (EstadoJuego.Instance != null) EstadoJuego.Instance.OnCambio -= Refrescar;
    }

    void Construir(Transform canvas)
    {
        float ancho = Columnas * Celda + (Columnas - 1) * Espacio + 80f;
        EstiloUI.Ventana(canvas, "VentanaGranero", "Granero", new Vector2(ancho, 1480f), Cerrar, out raiz,
                         out RectTransform contenido, out _);

        textoInfo = EstiloUI.Texto(contenido, "Info", 32f, TextAlignmentOptions.Center, EstiloUI.ColorTextoSuave, 22f);
        var ri = textoInfo.rectTransform;
        ri.anchorMin = new Vector2(0f, 1f); ri.anchorMax = new Vector2(1f, 1f); ri.pivot = new Vector2(0.5f, 1f);
        ri.anchoredPosition = Vector2.zero;
        ri.sizeDelta = new Vector2(0f, 90f);

        // Lista con desplazamiento
        var lista = EstiloUI.Hijo("Lista", contenido);
        lista.anchorMin = Vector2.zero; lista.anchorMax = Vector2.one;
        lista.offsetMin = Vector2.zero; lista.offsetMax = new Vector2(0f, -110f);
        var scroll = lista.gameObject.AddComponent<ScrollRect>();
        var vista = EstiloUI.Hijo("Vista", lista);
        EstiloUI.Estirar(vista);
        vista.gameObject.AddComponent<RectMask2D>();
        var toque = vista.gameObject.AddComponent<Image>();
        toque.color = new Color(0f, 0f, 0f, 0.01f);

        rejilla = EstiloUI.Hijo("Rejilla", vista);
        rejilla.anchorMin = new Vector2(0f, 1f); rejilla.anchorMax = new Vector2(1f, 1f); rejilla.pivot = new Vector2(0.5f, 1f);
        rejilla.anchoredPosition = Vector2.zero;
        var grid = rejilla.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(Celda, Celda);
        grid.spacing = new Vector2(Espacio, Espacio + 10f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Columnas;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.padding = new RectOffset(0, 0, 12, 24);
        rejilla.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = vista;
        scroll.content = rejilla;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        textoVacio = EstiloUI.Texto(contenido, "Vacio", 38f, TextAlignmentOptions.Center, EstiloUI.ColorTextoSuave, 24f);
        EstiloUI.Estirar(textoVacio.rectTransform, 40f);
        textoVacio.text = "Tu granero está vacío.\nCosecha, recoge productos o compra semillas en la tienda.";

        raiz.SetActive(false);
        ModalVentana.Marcar(raiz);
    }

    void Mostrar()
    {
        elegido = -1;
        raiz.transform.SetAsLastSibling();
        raiz.SetActive(true);
        if (EstadoJuego.Instance != null)
        {
            EstadoJuego.Instance.OnCambio -= Refrescar;
            EstadoJuego.Instance.OnCambio += Refrescar;
        }
        AudioJuego.Ui(AudioJuego.AbrirGranero);   // puerta de cobertizo
        Refrescar();
    }

    void Cerrar()
    {
        raiz.SetActive(false);
        elegido = -1;
        if (EstadoJuego.Instance != null) EstadoJuego.Instance.OnCambio -= Refrescar;
    }

    Celda_ CrearCelda(int indice)
    {
        var c = new Celda_();
        c.fondo = EstiloUI.Imagen(rejilla, "Celda" + indice, EstiloUI.Ranura, 32f);
        var b = c.fondo.gameObject.AddComponent<Button>();
        b.targetGraphic = c.fondo;
        EstiloUI.Pulsable(b);
        b.onClick.AddListener(() => Tocar(indice));

        c.icono = EstiloUI.Icono(c.fondo.transform, "Icono", null, 150f);
        EstiloUI.Colocar(c.icono.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(150f, 150f));

        c.anillo = EstiloUI.Imagen(c.fondo.transform, "Elegida", EstiloUI.Acento);
        EstiloUI.Redondear(c.anillo, 32f, true);
        c.anillo.raycastTarget = false;
        EstiloUI.Estirar(c.anillo.rectTransform, -3f);

        c.estrella = EstiloUI.Icono(c.fondo.transform, "Estrella", EstiloUI.Icono("estrella"), 50f);
        EstiloUI.Colocar(c.estrella.rectTransform, new Vector2(0f, 1f), new Vector2(-8f, 10f), new Vector2(50f, 50f));

        var ins = EstiloUI.Imagen(c.fondo.transform, "Cantidad", new Color(0.10f, 0.11f, 0.13f, 0.92f), 22f);
        ins.raycastTarget = false;
        EstiloUI.Colocar(ins.rectTransform, new Vector2(1f, 0f), new Vector2(8f, -12f), new Vector2(90f, 50f));
        c.cantidad = EstiloUI.Texto(ins.transform, "Texto", 32f, TextAlignmentOptions.Center, EstiloUI.ColorTexto, 18f);
        c.cantidad.textWrappingMode = TextWrappingModes.NoWrap;
        EstiloUI.Estirar(c.cantidad.rectTransform, 2f);
        return c;
    }

    void Tocar(int indice)
    {
        var j = EstadoJuego.Instance;
        if (j == null || indice >= orden.Count) return;

        if (elegido < 0) elegido = indice;                 // primer toque: se elige
        else if (elegido == indice) elegido = -1;          // tocar el mismo: se suelta
        else
        {
            Inventario.Intercambiar(j, orden, elegido, indice);   // segundo toque: cambian de lugar
            elegido = -1;
        }
        Refrescar();
    }

    void Refrescar()
    {
        if (raiz == null || !raiz.activeSelf) return;
        var j = EstadoJuego.Instance;
        orden = Inventario.Granero(j);
        if (elegido >= orden.Count) elegido = -1;

        while (celdas.Count < orden.Count) celdas.Add(CrearCelda(celdas.Count));
        for (int i = 0; i < celdas.Count; i++)
        {
            var c = celdas[i];
            bool usada = i < orden.Count;
            c.fondo.gameObject.SetActive(usada);
            if (!usada) continue;
            var item = orden[i];
            c.icono.sprite = Inventario.Icono(item);
            c.icono.enabled = c.icono.sprite != null;
            c.icono.color = Color.white;
            c.cantidad.text = "x" + Inventario.Cantidad(j, item);
            c.estrella.enabled = item == ItemInv.SemillaLegendaria;
            c.anillo.enabled = i == elegido;
        }

        textoVacio.gameObject.SetActive(orden.Count == 0);
        textoInfo.text = elegido >= 0
            ? Inventario.Nombre(orden[elegido]) + ": " + Inventario.Cantidad(j, orden[elegido]) + "\nAhora toca dónde quieres ponerlo."
            : "Toca un elemento y después otro para cambiarlos de lugar.";
    }
}
