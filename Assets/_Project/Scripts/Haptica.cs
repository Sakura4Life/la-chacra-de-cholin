using UnityEngine;

// Vibración del teléfono con distintas intensidades (Android). La usa Ajustes.Vibrar, que respeta el botón
// Vibración del menú de pausa. En el Editor no vibra: escribe en la consola qué vibración habría sonado.
//   Ligera      toquecito (recoger productos de los animales)
//   Media       click firme (pedido nuevo, foto, al activar la vibración)
//   Celebracion tres pulsos que suben (pedido entregado, hitos del tutorial, comprar un edificio)
//   Error       dos toques rápidos (algo que no se puede hacer)
//
// Cada vibración se marca como "respuesta táctil" (como la del teclado): Android 13+ y capas como HyperOS
// silencian las vibraciones sin tipo cuando la vibración multimedia está apagada, y así no se pierden.
// En los builds de desarrollo deja una línea [Vibración] en la consola (Console de Unity conectada al teléfono).
public static class Haptica
{
    public enum Tipo { Ligera, Media, Celebracion, Error }

    static float ultima = -10f;

#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject vibrador, atributos;
    static int sdk = -1;
    static bool fallo, amplitud;
    static string motivo = "";

    // VibrationAttributes.USAGE_TOUCH (Android 13+) y AudioAttributes.USAGE_ASSISTANCE_SONIFICATION (Android 8 a 12).
    const int UsoToque = 18, UsoSonidoInterfaz = 13;

    static bool Preparar()
    {
        if (fallo) return false;
        if (vibrador != null) return true;
        try
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
            using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var actividad = unity.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                if (sdk >= 31)
                {
                    // Android 12+: el vibrador por defecto del administrador de vibradores.
                    using (var admin = actividad.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                        if (admin != null) vibrador = admin.Call<AndroidJavaObject>("getDefaultVibrator");
                }
                if (vibrador == null) vibrador = actividad.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            if (vibrador == null) { motivo = "sin servicio de vibración"; fallo = true; return false; }
            if (!vibrador.Call<bool>("hasVibrator")) { motivo = "el teléfono dice que no tiene vibrador"; vibrador = null; fallo = true; return false; }
            amplitud = sdk >= 26 && vibrador.Call<bool>("hasAmplitudeControl");
            PrepararAtributos();
            Registro("vibrador listo · Android " + sdk + " · control de fuerza: " + (amplitud ? "sí" : "no")
                     + " · tipo: " + (atributos != null ? "respuesta táctil" : "sin tipo"));
        }
        catch (System.Exception e) { motivo = e.Message; vibrador = null; fallo = true; }
        return vibrador != null;
    }

    static void PrepararAtributos()
    {
        try
        {
            if (sdk >= 33)
            {
                using (var va = new AndroidJavaClass("android.os.VibrationAttributes"))
                    atributos = va.CallStatic<AndroidJavaObject>("createForUsage", UsoToque);
            }
            else if (sdk >= 26)
            {
                using (var b = new AndroidJavaObject("android.media.AudioAttributes$Builder"))
                {
                    using (b.Call<AndroidJavaObject>("setUsage", UsoSonidoInterfaz)) { }
                    atributos = b.Call<AndroidJavaObject>("build");
                }
            }
        }
        catch (System.Exception e) { atributos = null; Registro("sin tipo de vibración: " + e.Message); }
    }

    static void Vibrar(AndroidJavaObject efecto)
    {
        if (atributos != null)
        {
            try { vibrador.Call("vibrate", efecto, atributos); return; }
            catch (System.Exception e) { atributos = null; Registro("vibrar con tipo falló (" + e.Message + "); sin tipo"); }
        }
        vibrador.Call("vibrate", efecto);
    }

    static void Corto(long ms, int fuerza)
    {
        if (sdk >= 26)
        {
            using (var ve = new AndroidJavaClass("android.os.VibrationEffect"))
            using (var e = ve.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitud ? fuerza : -1))
                Vibrar(e);
        }
        else vibrador.Call("vibrate", ms);
    }

    static void Patron(long[] tiempos, int[] fuerzas)
    {
        if (sdk >= 26)
        {
            using (var ve = new AndroidJavaClass("android.os.VibrationEffect"))
            using (var e = amplitud
                       ? ve.CallStatic<AndroidJavaObject>("createWaveform", tiempos, fuerzas, -1)
                       : ve.CallStatic<AndroidJavaObject>("createWaveform", tiempos, -1))
                Vibrar(e);
        }
        else vibrador.Call("vibrate", tiempos, -1);
    }
#endif

    static void Registro(string texto)
    {
        if (Debug.isDebugBuild) Debug.Log("[Vibración] " + texto);
    }

    public static void Reproducir(Tipo tipo)
    {
        // Sin amontonar: dos vibraciones casi juntas se sienten como una sola zumbando (la celebración siempre pasa).
        float ahora = Time.unscaledTime;
        if (tipo != Tipo.Celebracion && ahora - ultima < 0.08f) return;
        ultima = ahora;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Preparar())
        {
            Registro(tipo + ": sin vibrador nativo (" + motivo + "); uso Handheld.Vibrate");
            if (tipo != Tipo.Ligera) Handheld.Vibrate();   // teléfono sin control fino: solo lo importante
            return;
        }
        try
        {
            // Duraciones pensadas para que se sientan también en motores sin control de fuerza.
            switch (tipo)
            {
                case Tipo.Ligera: Corto(18, 120); break;
                case Tipo.Media: Corto(35, 200); break;
                case Tipo.Celebracion:
                    Patron(new long[] { 0, 45, 80, 45, 80, 90 }, new[] { 0, 140, 0, 200, 0, 255 });
                    break;
                case Tipo.Error:
                    Patron(new long[] { 0, 40, 70, 40 }, new[] { 0, 220, 0, 220 });
                    break;
            }
            Registro(tipo.ToString());
        }
        catch (System.Exception e)
        {
            motivo = e.Message;
            Registro(tipo + ": ERROR " + e.Message + " → Handheld.Vibrate");
            fallo = true; vibrador = null;
            Handheld.Vibrate();
        }
#else
        if (Application.isEditor) Debug.Log("[Vibración] " + tipo);
#endif
    }
}
