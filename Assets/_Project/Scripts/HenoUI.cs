using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ventana del botón Heno del HUD (el único sitio donde se compra heno): muestra las raciones que tienes y deja
// elegir cuántas comprar, de una en una y hasta 10 por compra, igual que en la tienda. La cantidad elegida se
// mantiene después de comprar. Se crea por código la primera vez.
public class HenoUI : MonoBehaviour
{
    static HenoUI instancia;

    GameObject raiz;
    TMP_Text textoTienes, textoCantidad, textoComprar, textoMensaje;
    Button botonComprar, botonMenos, botonMas, botonMax;
    int cantidad = 1;
    const int MaximoPorCompra = 10;

    public static void Abrir()
    {
        if (instancia == null)
        {
            var canvas = InterfazJuego.Instance != null ? InterfazJuego.Instance.transform : null;
            if (canvas == null) return;
            instancia = canvas.gameObject.AddComponent<HenoUI>();
            instancia.Construir(canvas);
        }
        instancia.Mostrar();
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
        if (EstadoJuego.Instance != null) EstadoJuego.Instance.OnCambio -= Refrescar;
    }

    void Construir(Transform canvas)
    {
        EstiloUI.Ventana(canvas, "VentanaHeno", "Heno", new Vector2(880f, 1040f), Cerrar, out raiz,
                         out RectTransform contenido, out _);

        var icono = EstiloUI.Icono(contenido, "Icono", Inventario.Icono(ItemInv.Heno), 220f);
        EstiloUI.Colocar(icono.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(220f, 220f));

        textoTienes = EstiloUI.Texto(contenido, "Tienes", 44f, TextAlignmentOptions.Center, EstiloUI.ColorTexto, 28f);
        EstiloUI.Colocar(textoTienes.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(760f, 64f));

        var precio = EstiloUI.Texto(contenido, "Precio", 32f, TextAlignmentOptions.Center, EstiloUI.ColorTextoSuave, 22f);
        EstiloUI.Colocar(precio.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -296f), new Vector2(760f, 50f));
        precio.text = "Cada ración cuesta " + AnimalDatos.PrecioHeno + " monedas. Tus animales la comen.";

        // Selector de cantidad: [-]  n  [+]  [Máx]
        var fila = EstiloUI.Hijo("Cantidad", contenido);
        EstiloUI.Colocar(fila, new Vector2(0.5f, 1f), new Vector2(0f, -380f), new Vector2(720f, 120f));
        botonMenos = EstiloUI.Boton(fila, "Menos", "-", false, () => Cambiar(-1), out _, 30f, 60f);
        EstiloUI.Colocar((RectTransform)botonMenos.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
        var caja = EstiloUI.Imagen(fila, "Numero", EstiloUI.Fila, 30f);
        EstiloUI.Colocar(caja.rectTransform, new Vector2(0f, 0.5f), new Vector2(140f, 0f), new Vector2(200f, 120f));
        textoCantidad = EstiloUI.Texto(caja.transform, "Texto", 60f, TextAlignmentOptions.Center, EstiloUI.ColorTexto, 36f);
        EstiloUI.Estirar(textoCantidad.rectTransform, 6f);
        botonMas = EstiloUI.Boton(fila, "Mas", "+", false, () => Cambiar(+1), out _, 30f, 60f);
        EstiloUI.Colocar((RectTransform)botonMas.transform, new Vector2(0f, 0.5f), new Vector2(360f, 0f), new Vector2(120f, 120f));
        botonMax = EstiloUI.Boton(fila, "Max", "Máx", false, PonerMaximo, out _, 30f, 44f);
        EstiloUI.Colocar((RectTransform)botonMax.transform, new Vector2(0f, 0.5f), new Vector2(500f, 0f), new Vector2(220f, 120f));

        botonComprar = EstiloUI.Boton(contenido, "Comprar", "", true, Comprar, out textoComprar, 34f, 46f);
        EstiloUI.Colocar((RectTransform)botonComprar.transform, new Vector2(0.5f, 1f), new Vector2(0f, -530f), new Vector2(720f, 124f));

        textoMensaje = EstiloUI.Texto(contenido, "Mensaje", 32f, TextAlignmentOptions.Center, EstiloUI.Verde, 22f);
        EstiloUI.Colocar(textoMensaje.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -672f), new Vector2(760f, 90f));

        raiz.SetActive(false);
        ModalVentana.Marcar(raiz);
    }

    void Mostrar()
    {
        cantidad = 1;
        textoMensaje.text = "";
        raiz.transform.SetAsLastSibling();
        raiz.SetActive(true);
        if (EstadoJuego.Instance != null)
        {
            EstadoJuego.Instance.OnCambio -= Refrescar;
            EstadoJuego.Instance.OnCambio += Refrescar;
        }
        AudioJuego.Ui(AudioJuego.AbrirCorral);
        Refrescar();
    }

    void Cerrar()
    {
        raiz.SetActive(false);
        if (EstadoJuego.Instance != null) EstadoJuego.Instance.OnCambio -= Refrescar;
    }

    static bool Permitido(out string motivo)
    {
        var m = MisionController.Instance;
        motivo = m != null && m.SolarLibre ? "" : "Termina la misión del pollito primero.";
        return m != null && m.SolarLibre;
    }

    // Lo más que se puede elegir: lo que alcanzan tus monedas, hasta 10.
    int Maximo()
    {
        var j = EstadoJuego.Instance;
        int alcanza = j != null ? j.Monedas / Mathf.Max(1, AnimalDatos.PrecioHeno) : 1;
        return Mathf.Clamp(alcanza, 1, MaximoPorCompra);
    }

    void Cambiar(int delta)
    {
        cantidad = Mathf.Clamp(cantidad + delta, 1, Maximo());
        Refrescar();
    }

    void PonerMaximo()
    {
        cantidad = Maximo();
        Refrescar();
    }

    void Comprar()
    {
        var j = EstadoJuego.Instance;
        if (j == null) return;
        if (!Permitido(out string motivo))
        {
            AudioJuego.Ui(AudioJuego.Error);
            textoMensaje.color = EstiloUI.Peligro;
            textoMensaje.text = motivo;
            return;
        }
        if (j.ComprarHeno(cantidad, out int costo))
        {
            AudioJuego.Ui(AudioJuego.Comprar);
            textoMensaje.color = EstiloUI.Verde;
            textoMensaje.text = "Compraste " + cantidad + (cantidad == 1 ? " ración" : " raciones") + " de heno: -" + costo + " monedas.";
            // La cantidad se queda como estaba para poder repetir la compra.
        }
        else
        {
            AudioJuego.Ui(AudioJuego.Error);
            textoMensaje.color = EstiloUI.Peligro;
            textoMensaje.text = "No te alcanzan las monedas.";
        }
        Refrescar();
    }

    void Refrescar()
    {
        if (raiz == null || !raiz.activeSelf) return;
        var j = EstadoJuego.Instance;
        int heno = j != null ? j.Heno : 0;
        textoTienes.text = "Tienes " + heno + (heno == 1 ? " ración" : " raciones");
        textoCantidad.text = cantidad.ToString();
        int costo = cantidad * AnimalDatos.PrecioHeno;
        textoComprar.text = "Comprar por " + costo + " monedas";
        bool puede = Permitido(out string motivo) && j != null && j.Monedas >= costo;
        botonComprar.interactable = puede;
        botonMenos.interactable = cantidad > 1;
        botonMas.interactable = cantidad < Maximo();
        if (!Permitido(out _) && string.IsNullOrEmpty(textoMensaje.text))
        {
            textoMensaje.color = EstiloUI.ColorTextoSuave;
            textoMensaje.text = motivo;
        }
    }
}
