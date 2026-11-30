using System.Collections.Generic;
using UnityEngine;

// Busca los sonidos en Assets/Resources/Audio/<ruta>. Todos los archivos (.wav, .ogg, .mp3) que haya en una carpeta
// se usan como variantes y el juego elige uno al azar, sin repetir el último. No hay que conectar nada a mano:
// para cambiar un sonido basta con reemplazar o añadir archivos en esa carpeta.
public static class CatalogoSonidos
{
    static readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();
    static readonly Dictionary<string, int> ultimo = new Dictionary<string, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        cache.Clear();
        ultimo.Clear();
    }

    public static AudioClip[] Carpeta(string ruta)
    {
        AudioClip[] clips;
        if (!cache.TryGetValue(ruta, out clips))
        {
            clips = Resources.LoadAll<AudioClip>("Audio/" + ruta);
            cache[ruta] = clips;
        }
        return clips;
    }

    // Un clip al azar de la carpeta (null si está vacía).
    public static AudioClip Azar(string ruta)
    {
        var clips = Carpeta(ruta);
        if (clips == null || clips.Length == 0) return null;
        if (clips.Length == 1) return clips[0];

        int previo;
        if (!ultimo.TryGetValue(ruta, out previo)) previo = -1;
        int i = Random.Range(0, clips.Length);
        if (i == previo) i = (i + 1) % clips.Length;
        ultimo[ruta] = i;
        return clips[i];
    }
}
