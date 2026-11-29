using System.Collections;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Se crea sola al abrir la app (no hay que ponerla en ninguna escena).
// 1) En Android, Unity limita a 30 FPS si no se pide otra cosa: aqui se pide 60 y sin sincronia vertical.
// 2) ARCore entrega la imagen de la camara a 30 FPS en la configuracion por defecto. Si el telefono ofrece una
//    configuracion de camara con mas FPS, se elige (la mas cercana a 1280x720); si no, se deja la que hay.
// El resultado queda en el log de Unity (etiqueta "Rendimiento") y en rendimiento_ar.txt dentro de la carpeta de datos de la app.
public class AjustesRendimiento : MonoBehaviour
{
    const string Etiqueta = "[Rendimiento] ";
    const int FpsObjetivo = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Crear()
    {
        Application.targetFrameRate = FpsObjetivo;
        QualitySettings.vSyncCount = 0;
        var go = new GameObject("AjustesRendimiento");
        DontDestroyOnLoad(go);
        go.AddComponent<AjustesRendimiento>();
    }

    private IEnumerator Start()
    {
        var informe = new StringBuilder();
        informe.AppendLine("Application.targetFrameRate = " + Application.targetFrameRate);

        ARCameraManager camara = null;
        float espera = 0f;
        while (espera < 30f)
        {
            camara = FindFirstObjectByType<ARCameraManager>(FindObjectsInactive.Include);
            if (camara != null && camara.enabled && camara.subsystem != null && camara.subsystem.running) break;
            camara = null;
            yield return new WaitForSeconds(0.25f);
            espera += 0.25f;
        }

        if (camara == null)
        {
            informe.AppendLine("No se encontro la camara AR en 30 s: no se cambia la configuracion de camara.");
            Guardar(informe);
            yield break;
        }

        try
        {
            ElegirConfiguracion(camara, informe);
        }
        catch (System.Exception e)
        {
            informe.AppendLine("Error al elegir configuracion de camara: " + e.Message);
        }
        Guardar(informe);
    }

    private static void ElegirConfiguracion(ARCameraManager camara, StringBuilder informe)
    {
        var actual = camara.currentConfiguration;
        int fpsActual = actual.HasValue ? (actual.Value.framerate ?? 30) : 30;
        informe.AppendLine("Configuracion actual: " + Describir(actual));

        using (NativeArray<XRCameraConfiguration> lista = camara.GetConfigurations(Allocator.Temp))
        {
            informe.AppendLine("Configuraciones disponibles: " + lista.Length);
            XRCameraConfiguration? mejor = null;
            int mejorFps = fpsActual;
            long mejorDistancia = long.MaxValue;
            for (int i = 0; i < lista.Length; i++)
            {
                var c = lista[i];
                int fps = c.framerate ?? 30;
                informe.AppendLine("  " + c.width + "x" + c.height + " @ " + fps + " FPS");
                if (c.width > 1920 || c.height > 1920) continue;
                long distancia = System.Math.Abs((long)c.width * c.height - 1280L * 720L);
                if (fps > mejorFps || (fps == mejorFps && mejor.HasValue && distancia < mejorDistancia))
                {
                    mejor = c; mejorFps = fps; mejorDistancia = distancia;
                }
            }

            if (mejor.HasValue && mejorFps > fpsActual)
            {
                camara.currentConfiguration = mejor.Value;
                informe.AppendLine("ELEGIDA: " + Describir(mejor));
            }
            else
            {
                informe.AppendLine("Ninguna configuracion supera " + fpsActual + " FPS: se conserva la actual.");
            }
        }
    }

    private static string Describir(XRCameraConfiguration? c)
    {
        if (!c.HasValue) return "(ninguna)";
        return c.Value.width + "x" + c.Value.height + " @ " + (c.Value.framerate ?? 30) + " FPS";
    }

    private static void Guardar(StringBuilder informe)
    {
        string texto = informe.ToString();
        Debug.Log(Etiqueta + texto);
        try { File.WriteAllText(Path.Combine(Application.persistentDataPath, "rendimiento_ar.txt"), texto); }
        catch (System.Exception) { }
    }
}
