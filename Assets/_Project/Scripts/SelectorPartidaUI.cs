using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ventana "Partidas": las 3 ranuras de guardado. Se abre sola al iniciar el juego (hay que elegir una para
// seguir) y desde el botón "Cambiar partida" del menú de pausa. Cada ranura muestra su día, sus monedas y
// cuándo se guardó; una vacía empieza desde el tutorial. Borrar pide tocar dos veces. Se crea por código.
public class SelectorPartidaUI : MonoBehaviour
{
    const string Motivo = "Partidas";
    const float Confirmacion = 3f;
    const int OrdenSelector = 900;

    static SelectorPartidaUI instancia;

    GameObject raiz, botonCerrar;
    bool alInicio;
    readonly Fila[] filas = new Fila[Guardado.Ranuras];

    class Fila
    {
        public int ranura;
        public Image fondo;
        public TMP_Text titulo, detalle, textoJugar, textoBorrar;
        public Button jugar, borrar;
        public float confirmaHasta;
    }

    // alInicio: al abrir el juego no hay botón Cerrar; hay que elegir una partida.
    public static void Abrir(bool alInicio)
    {
        if (instancia == null)
        {
            var canvas = InterfazJuego.Instance != null ? InterfazJuego.Instance.transform : null;
            if (canvas == null)
            {
                // Sin interfaz no se puede preguntar: se sigue con la última partida usada.
                if (alInicio) Guardado.Elegir(Guardado.Ranura);
                return;
            }
            instancia = canvas.gameObject.AddComponent<SelectorPartidaUI>();
            instancia.Construir(canvas);
        }
        instancia.Mostrar(alInicio);
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
        PausaJuego.Soltar(Motivo);
    }

    void Construir(Transform canvas)
    {
        EstiloUI.Ventana(canvas, "VentanaPartidas", "Partidas", new Vector2(900f, 1260f), Cerrar, out raiz,
                         out RectTransform contenido, out _);
        botonCerrar = raiz.transform.Find("Panel/BotonCerrar")?.gameObject;
        // Panel opaco: es lo primero que se ve al abrir el juego y no debe transparentar los avisos de detrás.
        var fondo = raiz.transform.Find("Panel")?.GetComponent<Image>();
        if (fondo != null) { var c = fondo.color; c.a = 1f; fondo.color = c; }

        var ayuda = EstiloUI.Texto(contenido, "Ayuda", 32f, TextAlignmentOptions.Center, EstiloUI.ColorTextoSuave, 22f);
        EstiloUI.Colocar(ayuda.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(800f, 60f));
        ayuda.text = "Elige con qué partida jugar.";

        for (int i = 0; i < filas.Length; i++)
        {
            int r = i + 1;
            var f = new Fila { ranura = r };
            f.fondo = EstiloUI.Imagen(contenido, "Ranura" + r, EstiloUI.Fila, 34f);
            EstiloUI.Colocar(f.fondo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f - i * 300f), new Vector2(800f, 280f));
            var t = f.fondo.transform;

            f.titulo = EstiloUI.Texto(t, "Titulo", 44f, TextAlignmentOptions.Left, EstiloUI.ColorTexto, 30f);
            EstiloUI.Colocar(f.titulo.rectTransform, new Vector2(0f, 1f), new Vector2(36f, -22f), new Vector2(728f, 60f));

            f.detalle = EstiloUI.Texto(t, "Detalle", 30f, TextAlignmentOptions.TopLeft, EstiloUI.ColorTextoSuave, 22f);
            EstiloUI.Colocar(f.detalle.rectTransform, new Vector2(0f, 1f), new Vector2(36f, -86f), new Vector2(728f, 76f));

            f.borrar = EstiloUI.Boton(t, "Borrar", "Borrar", false, () => Borrar(f), out f.textoBorrar, 28f, 36f);
            EstiloUI.Colocar((RectTransform)f.borrar.transform, new Vector2(0f, 0f), new Vector2(30f, 24f), new Vector2(300f, 96f));

            f.jugar = EstiloUI.Boton(t, "Jugar", "Jugar", true, () => Jugar(f), out f.textoJugar, 28f, 38f);
            EstiloUI.Colocar((RectTransform)f.jugar.transform, new Vector2(1f, 0f), new Vector2(-30f, 24f), new Vector2(400f, 96f));

            filas[i] = f;
        }

        raiz.SetActive(false);
        ModalVentana.Marcar(raiz);
    }

    void Mostrar(bool inicio)
    {
        alInicio = inicio;
        if (botonCerrar != null) botonCerrar.SetActive(!inicio);
        foreach (var f in filas) f.confirmaHasta = 0f;
        raiz.transform.SetAsLastSibling();
        raiz.SetActive(true);
        // Por encima de todo el HUD (avisos y diálogo de Cholin incluidos); solo el efecto de entrega va más arriba.
        var lienzo = raiz.GetComponent<Canvas>();
        if (lienzo != null) { lienzo.overrideSorting = true; lienzo.sortingOrder = OrdenSelector; }
        PausaJuego.Pedir(Motivo);
        Refrescar();
    }

    void Cerrar()
    {
        if (alInicio) return;   // al inicio hay que elegir una partida
        raiz.SetActive(false);
        PausaJuego.Soltar(Motivo);
    }

    void Update()
    {
        if (raiz == null || !raiz.activeSelf) return;
        foreach (var f in filas)
        {
            if (f.confirmaHasta > 0f && Time.unscaledTime > f.confirmaHasta)
            {
                f.confirmaHasta = 0f;
                Refrescar();
            }
        }
    }

    // Con una partida ya cargada, la ranura actual es la que se está jugando.
    bool EsActual(int r) { return !alInicio && r == Guardado.Ranura; }

    void Refrescar()
    {
        foreach (var f in filas)
        {
            var d = Guardado.Leer(f.ranura);
            bool actual = EsActual(f.ranura);

            f.titulo.text = "Partida " + f.ranura + (actual ? "  <color=#F6B73C>(jugando)</color>" : "");
            f.detalle.text = d == null ? "Vacía. Empieza desde el tutorial." : Resumen(d);
            f.textoJugar.text = actual ? "Seguir" : d == null ? "Empezar" : "Jugar";

            f.borrar.interactable = d != null || actual;
            bool confirmando = f.confirmaHasta > 0f;
            f.textoBorrar.text = confirmando ? "¿Seguro?" : "Borrar";
            var img = f.borrar.GetComponent<Image>();
            if (img != null) img.color = confirmando ? EstiloUI.Peligro : EstiloUI.ColorBoton;
            f.fondo.color = actual ? new Color(0.27f, 0.30f, 0.25f, 1f) : EstiloUI.Fila;
        }
    }

    static string Resumen(DatosGuardado d)
    {
        int monedas = d.estado != null ? d.estado.monedas : 0;
        string linea = "Día " + Mathf.Max(1, d.dia) + " · " + monedas + " monedas";
        if (d.tutorial < 4) linea += " · en el tutorial";   // 4 = TutorialController.Paso.Completo
        if (d.fecha > 0)
        {
            try { linea += "\nGuardada el " + new DateTime(d.fecha).ToString("dd/MM/yyyy HH:mm"); }
            catch { }
        }
        return linea;
    }

    void Jugar(Fila f)
    {
        AudioJuego.Ui(AudioJuego.Click);
        if (EsActual(f.ranura)) { Cerrar(); return; }

        raiz.SetActive(false);
        PausaJuego.Soltar(Motivo);
        Guardado.Elegir(f.ranura);   // con una partida cargada, guarda y recarga la escena
    }

    void Borrar(Fila f)
    {
        if (f.confirmaHasta <= 0f || Time.unscaledTime > f.confirmaHasta)
        {
            f.confirmaHasta = Time.unscaledTime + Confirmacion;
            AudioJuego.Ui(AudioJuego.Error);
            Refrescar();
            return;
        }

        f.confirmaHasta = 0f;
        bool actual = EsActual(f.ranura);
        if (actual)
        {
            raiz.SetActive(false);
            PausaJuego.Soltar(Motivo);
        }
        Guardado.BorrarRanura(f.ranura);   // si es la actual, recarga la escena vacía
        if (!actual) Refrescar();
    }
}
