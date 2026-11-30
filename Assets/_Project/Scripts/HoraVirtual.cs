using TMPro;
using UnityEngine;

// Reloj del juego: un día completo de 24 horas (antes saltaba de las 18:00 a las 6:00 del día siguiente).
// El día nuevo empieza al amanecer (6:00). Por la noche la luz baja y se vuelve azulada, sin dejar la granja a oscuras.
public class HoraVirtual : MonoBehaviour
{
    public static HoraVirtual Instance { get; private set; }

    [SerializeField] TMP_Text textoHora;
    [SerializeField] Light sol;
    [Tooltip("Minutos reales que dura un día completo del juego (24 horas). 24 = una hora del juego por minuto.")]
    [SerializeField] float minutosDiaCompleto = 24f;
    [SerializeField] float horaInicio = 6f;

    [Header("Luz")]
    [SerializeField] Color colorAmanecer = new Color(1.00f, 0.75f, 0.50f);
    [SerializeField] Color colorMediodia = new Color(1.00f, 0.97f, 0.90f);
    [SerializeField] Color colorAtardecer = new Color(1.00f, 0.55f, 0.30f);
    [SerializeField] Color colorNoche = new Color(0.55f, 0.66f, 1.00f);
    [Tooltip("Intensidad de la luz por la noche, respecto a la del día.")]
    [SerializeField] float intensidadNoche = 0.55f;

    float progreso;        // 0..1 del día completo; 0 = horaInicio (amanecer)
    float intensidadDia = -1f;

    public float Progreso => progreso;
    public int Dia { get; private set; } = 1;

    // Hora del juego (0..24).
    public float Hora => Mathf.Repeat(horaInicio + progreso * 24f, 24f);

    // Para el ícono del HUD.
    public bool EsAtardecer { get { float h = Hora; return h >= 17f && h < 19.5f; } }
    public bool EsNoche { get { float h = Hora; return h >= 19.5f || h < 5.5f; } }

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        if (sol != null) intensidadDia = sol.intensity;
        Aplicar();
    }

    void Update()
    {
        // El tiempo solo corre cuando la granja está colocada.
        if (!ControladorGranja.GranjaColocada) return;

        progreso += Time.deltaTime / (Mathf.Max(0.1f, minutosDiaCompleto) * 60f);
        if (progreso >= 1f)
        {
            progreso -= 1f;
            Dia++;
            if (TutorialController.Instance != null)
                TutorialController.Instance.Avisar($"Amanece el día {Dia}.", 4f);
        }
        Aplicar();
    }

    public void Restaurar(float nuevoProgreso, int dia)
    {
        progreso = Mathf.Repeat(nuevoProgreso, 1f);
        Dia = Mathf.Max(1, dia);
        Aplicar();
    }

    void Aplicar()
    {
        float hora = Hora;
        int h = (int)hora;
        int m = (int)((hora - h) * 60f);
        if (textoHora != null) textoHora.text = $"{h:00}:{m:00}";

        if (sol == null) return;
        if (intensidadDia < 0f) intensidadDia = sol.intensity;

        // De día (6 a 18) el sol cruza el cielo como antes.
        float dia = Mathf.InverseLerp(6f, 18f, hora);
        Color colorDia = dia < 0.5f
            ? Color.Lerp(colorAmanecer, colorMediodia, dia * 2f)
            : Color.Lerp(colorMediodia, colorAtardecer, (dia - 0.5f) * 2f);

        // Cuánto es de noche: 0 de 6:00 a 18:00, sube hasta 1 entre 18:00 y 20:00 y baja entre 5:00 y 6:00.
        float noche;
        if (hora >= 6f && hora < 18f) noche = 0f;
        else if (hora >= 18f && hora < 20f) noche = Mathf.SmoothStep(0f, 1f, (hora - 18f) / 2f);
        else if (hora >= 5f && hora < 6f) noche = Mathf.SmoothStep(1f, 0f, hora - 5f);
        else noche = 1f;

        float anguloDia = Mathf.Lerp(20f, 160f, dia);
        sol.transform.rotation = Quaternion.Euler(Mathf.Lerp(anguloDia, 55f, noche), -30f, 0f);
        sol.color = Color.Lerp(colorDia, colorNoche, noche);
        sol.intensity = intensidadDia * Mathf.Lerp(1f, intensidadNoche, noche);
    }
}
