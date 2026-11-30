using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menú de pausa. Se ordena por código (no hay que tocar la escena):
//   Continuar
//   Volumen general
//   Música | Ambiente
//   Efectos | Vibración
//   Tamaño de mesa
//   Reiniciar escaneo   (antes estaba en la pantalla principal)
//   Nueva partida
// Los botones de sonido no son Sí/No: cada toque pasa por Alto → Normal → Bajo → No.
public class PausaUI : MonoBehaviour
{
    [SerializeField] Button botonPausa;
    [SerializeField] GameObject panel;
    [SerializeField] Button botonContinuar;
    [SerializeField] Button botonVibracion;
    [SerializeField] TMP_Text textoVibracion;
    [SerializeField] Button botonTamanoMesa;
    [SerializeField] Button botonNuevaPartida;
    [SerializeField] TMP_Text textoNuevaPartida;
    [SerializeField] float escalaMesa = 0.3f;

    const string Motivo = PausaJuego.MotivoMenu;

    const float Arriba = 150f;     // espacio para el título
    const float Paso = 138f;       // distancia entre filas
    const float AltoFila = 116f;
    const float Lateral = 50f;     // margen izquierdo y derecho
    const float Hueco = 20f;       // separación entre los dos botones de una fila

    bool confirmandoBorrado;
    float venceConfirmacion;

    Button botonGeneral, botonMusica, botonAmbiente, botonEfectos, botonReiniciar;
    TMP_Text textoGeneral, textoMusica, textoAmbiente, textoEfectos;
    ControladorGranja controlador;

    void Start()
    {
        panel.SetActive(false);
        ModalVentana.Marcar(panel);
        botonPausa.onClick.AddListener(Abrir);
        botonContinuar.onClick.AddListener(Continuar);
        botonVibracion.onClick.AddListener(AlternarVibracion);
        botonTamanoMesa.onClick.AddListener(TamanoMesa);
        botonNuevaPartida.onClick.AddListener(NuevaPartida);
        controlador = FindFirstObjectByType<ControladorGranja>();
        Ordenar();
        Refrescar();
    }

    void Ordenar()
    {
        var padre = botonVibracion.transform.parent;
        botonGeneral = Copiar("BotonVolumenGeneral", padre, out textoGeneral);
        botonMusica = Copiar("BotonMusica", padre, out textoMusica);
        botonAmbiente = Copiar("BotonAmbiente", padre, out textoAmbiente);
        botonEfectos = Copiar("BotonEfectos", padre, out textoEfectos);
        botonReiniciar = Copiar("BotonReiniciarEscaneo", padre, out TMP_Text textoReiniciar);
        textoReiniciar.text = "Reiniciar escaneo";

        botonGeneral.onClick.AddListener(() => { Ajustes.General = Ajustes.Siguiente(Ajustes.General); Refrescar(); });
        botonMusica.onClick.AddListener(() => { Ajustes.Musica = Ajustes.Siguiente(Ajustes.Musica); Refrescar(); });
        botonAmbiente.onClick.AddListener(() => { Ajustes.Ambiente = Ajustes.Siguiente(Ajustes.Ambiente); Refrescar(); });
        botonEfectos.onClick.AddListener(() => { Ajustes.Efectos = Ajustes.Siguiente(Ajustes.Efectos); Refrescar(); });
        botonReiniciar.onClick.AddListener(ReiniciarEscaneo);

        int fila = 0;
        Completa(botonContinuar, fila++);
        Completa(botonGeneral, fila++);
        Mitad(botonMusica, fila, true); Mitad(botonAmbiente, fila++, false);
        Mitad(botonEfectos, fila, true); Mitad(botonVibracion, fila++, false);
        Completa(botonTamanoMesa, fila++);
        Completa(botonReiniciar, fila++);
        Completa(botonNuevaPartida, fila++);

        var rp = panel.GetComponent<RectTransform>();
        rp.sizeDelta = new Vector2(Mathf.Max(rp.sizeDelta.x, 840f), Arriba + fila * Paso + 30f);

        // Colores: Continuar dorado, Nueva partida en rojo suave, el resto gris.
        foreach (var b in new[] { botonGeneral, botonMusica, botonAmbiente, botonEfectos, botonVibracion, botonTamanoMesa, botonReiniciar })
            Pintar(b, EstiloUI.ColorBoton, EstiloUI.ColorTexto);
        Pintar(botonContinuar, EstiloUI.Acento, EstiloUI.ColorTextoAcento);
        Pintar(botonNuevaPartida, new Color(0.55f, 0.24f, 0.21f, 1f), EstiloUI.ColorTexto);

        foreach (var t in panel.GetComponentsInChildren<TMP_Text>(true))
        {
            EstiloUI.AplicarFuente(t);
            if (t.GetComponentInParent<Button>() != null) AjustarTexto(t);
        }
    }

    Button Copiar(string nombre, Transform padre, out TMP_Text texto)
    {
        var copia = Instantiate(botonVibracion.gameObject, padre);
        copia.name = nombre;
        texto = copia.GetComponentInChildren<TMP_Text>(true);
        return copia.GetComponent<Button>();
    }

    static void Completa(Button b, int fila)
    {
        var r = (RectTransform)b.transform;
        r.anchorMin = new Vector2(0f, 1f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.sizeDelta = new Vector2(-Lateral * 2f, AltoFila);
        r.anchoredPosition = new Vector2(0f, -(Arriba + fila * Paso));
    }

    // Botón de media fila (izquierda o derecha).
    static void Mitad(Button b, int fila, bool izquierda)
    {
        var r = (RectTransform)b.transform;
        r.anchorMin = new Vector2(izquierda ? 0f : 0.5f, 1f);
        r.anchorMax = new Vector2(izquierda ? 0.5f : 1f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.sizeDelta = new Vector2(-(Lateral + Hueco / 2f), AltoFila);
        float desplazamiento = (Lateral - Hueco / 2f) / 2f;
        r.anchoredPosition = new Vector2(izquierda ? desplazamiento : -desplazamiento, -(Arriba + fila * Paso));
    }

    static void Pintar(Button b, Color fondo, Color letra)
    {
        var img = b.GetComponent<Image>();
        if (img != null) { img.color = fondo; EstiloUI.Redondear(img, 30f); }
        foreach (var t in b.GetComponentsInChildren<TMP_Text>(true)) t.color = letra;
        EstiloUI.Pulsable(b);
    }

    static void AjustarTexto(TMP_Text t)
    {
        t.enableAutoSizing = true;
        t.fontSizeMin = 24f;
        t.fontSizeMax = 40f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
    }

    void Update()
    {
        if (PausaJuego.PendienteReabrir && ControladorGranja.GranjaColocada && !panel.activeSelf)
        {
            PausaJuego.PendienteReabrir = false;
            Abrir();
        }

        if (panel.activeSelf && confirmandoBorrado && Time.unscaledTime > venceConfirmacion)
        {
            confirmandoBorrado = false;
            Refrescar();
        }
    }

    void Abrir()
    {
        confirmandoBorrado = false;
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        PausaJuego.Pedir(Motivo);
        Guardado.GuardarAhora();
        Refrescar();
    }

    void Continuar()
    {
        panel.SetActive(false);
        PausaJuego.Soltar(Motivo);
    }

    void AlternarVibracion()
    {
        Ajustes.Vibracion = !Ajustes.Vibracion;
        if (Ajustes.Vibracion) Ajustes.Vibrar(Haptica.Tipo.Media);   // confirmación: así se siente cómo vibra
        Refrescar();
    }

    void TamanoMesa()
    {
        bool hayGranja = RaizGranja.Instance != null && ControladorGranja.GranjaColocada;
        if (hayGranja) RaizGranja.Instance.transform.localScale = Vector3.one * escalaMesa;

        Continuar();
        if (TutorialController.Instance != null)
            TutorialController.Instance.Avisar(hayGranja ? "Tamaño de mesa aplicado." : "Primero coloca tu granja.");
    }

    // Borra los planos detectados y vuelve a escanear (lo que hacía el botón Reiniciar de la pantalla).
    void ReiniciarEscaneo()
    {
        Continuar();
        if (controlador == null) controlador = FindFirstObjectByType<ControladorGranja>();
        if (controlador != null && controlador.Granja != null) controlador.ReiniciarEscaneo();
        else if (TutorialController.Instance != null) TutorialController.Instance.Avisar("Primero coloca tu granja.");
    }

    void NuevaPartida()
    {
        if (!confirmandoBorrado || Time.unscaledTime > venceConfirmacion)
        {
            confirmandoBorrado = true;
            venceConfirmacion = Time.unscaledTime + 3f;
            Refrescar();
            return;
        }

        Guardado.Borrar();
        PausaJuego.Limpiar();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void Refrescar()
    {
        textoVibracion.text = Ajustes.Vibracion ? "Vibración: Sí" : "Vibración: No";
        if (textoGeneral != null) textoGeneral.text = "Volumen general: " + Ajustes.Texto(Ajustes.General);
        if (textoMusica != null) textoMusica.text = "Música: " + Ajustes.Texto(Ajustes.Musica);
        if (textoAmbiente != null) textoAmbiente.text = "Ambiente: " + Ajustes.Texto(Ajustes.Ambiente);
        if (textoEfectos != null) textoEfectos.text = "Efectos: " + Ajustes.Texto(Ajustes.Efectos);
        if (botonReiniciar != null) botonReiniciar.interactable = controlador != null && controlador.Granja != null;
        textoNuevaPartida.text = confirmandoBorrado ? "¿Seguro? Toca otra vez" : "Nueva partida";
    }
}
