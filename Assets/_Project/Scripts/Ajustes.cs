using UnityEngine;

// Opciones del menú de pausa. Se guardan en el teléfono (PlayerPrefs) y se leen una sola vez.
// Los sonidos tienen cuatro niveles: cada toque del botón pasa por Alto → Normal → Bajo → No.
public static class Ajustes
{
    public enum Nivel { No, Bajo, Normal, Alto }

    const string ClaveVibracion = "ajuste_vibracion";
    const string ClaveGeneral = "nivel_general";
    const string ClaveMusica = "nivel_musica";
    const string ClaveAmbiente = "nivel_ambiente";
    const string ClaveEfectos = "nivel_efectos";

    // Claves de la versión anterior (Sí/No), para respetar lo que ya habías apagado.
    const string ViejaMusica = "ajuste_musica";
    const string ViejaAmbiente = "ajuste_ambiente";
    const string ViejaEfectos = "ajuste_efectos";

    static int vibracion = -1, general = -1, musica = -1, ambiente = -1, efectos = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { vibracion = general = musica = ambiente = efectos = -1; }

    public static bool Vibracion
    {
        get { if (vibracion < 0) vibracion = PlayerPrefs.GetInt(ClaveVibracion, 1); return vibracion == 1; }
        set { vibracion = value ? 1 : 0; PlayerPrefs.SetInt(ClaveVibracion, vibracion); PlayerPrefs.Save(); }
    }

    // Volumen de todo el juego.
    public static Nivel General { get => Leer(ClaveGeneral, null, Nivel.Alto, ref general); set => Escribir(ClaveGeneral, ref general, value); }
    // Música de fondo.
    public static Nivel Musica { get => Leer(ClaveMusica, ViejaMusica, Nivel.Normal, ref musica); set => Escribir(ClaveMusica, ref musica, value); }
    // Sonido ambiente (viento y pájaros).
    public static Nivel Ambiente { get => Leer(ClaveAmbiente, ViejaAmbiente, Nivel.Normal, ref ambiente); set => Escribir(ClaveAmbiente, ref ambiente, value); }
    // Efectos de sonido y voces de los animales.
    public static Nivel Efectos { get => Leer(ClaveEfectos, ViejaEfectos, Nivel.Normal, ref efectos); set => Escribir(ClaveEfectos, ref efectos, value); }

    public static Nivel Siguiente(Nivel n) { return n == Nivel.No ? Nivel.Alto : n - 1; }

    public static string Texto(Nivel n)
    {
        switch (n)
        {
            case Nivel.Alto: return "Alto";
            case Nivel.Normal: return "Normal";
            case Nivel.Bajo: return "Bajo";
            default: return "No";
        }
    }

    // Multiplicador de volumen de música, ambiente y efectos.
    public static float Factor(Nivel n)
    {
        switch (n)
        {
            case Nivel.Alto: return 1f;
            case Nivel.Normal: return 0.7f;
            case Nivel.Bajo: return 0.4f;
            default: return 0f;
        }
    }

    public static float FactorGeneral
    {
        get
        {
            switch (General)
            {
                case Nivel.Alto: return 1f;
                case Nivel.Normal: return 0.75f;
                case Nivel.Bajo: return 0.45f;
                default: return 0f;
            }
        }
    }

    // Las voces de los animales siguen al nivel de efectos (en Normal casi a volumen completo: se oyen por distancia).
    public static float FactorAnimales
    {
        get
        {
            switch (Efectos)
            {
                case Nivel.Alto: return 1f;
                case Nivel.Normal: return 0.85f;
                case Nivel.Bajo: return 0.45f;
                default: return 0f;
            }
        }
    }

    static Nivel Leer(string clave, string vieja, Nivel defecto, ref int cache)
    {
        if (cache < 0)
        {
            if (PlayerPrefs.HasKey(clave)) cache = PlayerPrefs.GetInt(clave, (int)defecto);
            else if (vieja != null && PlayerPrefs.HasKey(vieja)) cache = PlayerPrefs.GetInt(vieja, 1) == 0 ? (int)Nivel.No : (int)defecto;
            else cache = (int)defecto;
            cache = Mathf.Clamp(cache, 0, 3);
        }
        return (Nivel)cache;
    }

    static void Escribir(string clave, ref int cache, Nivel valor)
    {
        cache = (int)valor;
        PlayerPrefs.SetInt(clave, cache);
        PlayerPrefs.Save();
    }

    // Vibración del teléfono si el jugador la tiene activada. Sin tipo = celebración (los hitos de siempre).
    public static void Vibrar(Haptica.Tipo tipo = Haptica.Tipo.Celebracion)
    {
        if (Vibracion) Haptica.Reproducir(tipo);
        else if (Debug.isDebugBuild) Debug.Log("[Vibración] " + tipo + ": apagada en los ajustes");
    }
}
