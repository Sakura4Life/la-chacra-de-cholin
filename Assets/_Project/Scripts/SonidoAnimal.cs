using System.Collections.Generic;
using UnityEngine;

// Voz de un animal del corral (y de la gallina del tutorial): sonido 3D. Los clips salen de
// Assets/Resources/Audio/Animales/<Especie>/ (ver CatalogoSonidos). Las crías usan el pollito (aves)
// o el sonido de su especie más agudo. Se añade sola desde AnimalVisual y Gallina.
//
// La granja mide unos 50 cm (escala 0,5), así que las distancias se miden en "unidades de granja" y se
// ajustan solas a su tamaño: el animal al que te acercas se oye mucho más fuerte y habla más a menudo
// que los lejanos, y tiene prioridad para hablar aunque otro acabe de hacerlo.
public class SonidoAnimal : MonoBehaviour
{
    // Distancias en unidades de granja (1 = el ancho aproximado de la granja).
    const float Cerca = 0.2f;        // a esta distancia o menos: volumen completo
    const float Lejos = 1.6f;        // a partir de aquí ya casi no se oye
    const float Silencio = 3f;       // a partir de aquí no se oye nada

    static readonly List<SonidoAnimal> todos = new List<SonidoAnimal>();
    static float proximoGlobal;      // evita que los animales lejanos hablen todos a la vez
    static AnimationCurve curva;

    IAnimalVendible animal;
    AudioSource fuente;
    float proximo;
    bool saltarGlobal;
    float escalaAplicada = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        proximoGlobal = 0f;
        todos.Clear();
    }

    void Awake()
    {
        animal = GetComponent<IAnimalVendible>();

        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 1f;                       // sonido 3D
        fuente.dopplerLevel = 0f;                       // el celular se mueve: sin efecto Doppler
        fuente.rolloffMode = AudioRolloffMode.Custom;
        fuente.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Curva());
        AjustarDistancias();

        proximo = Time.time + Random.Range(2f, 8f);
    }

    void OnEnable() { if (!todos.Contains(this)) todos.Add(this); }
    void OnDisable() { todos.Remove(this); }

    // Volumen según la distancia (eje X: 0 = pegado, 1 = distancia de silencio).
    static AnimationCurve Curva()
    {
        if (curva != null) return curva;
        float c = Cerca / Silencio, l = Lejos / Silencio;
        curva = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(c, 1f),
            new Keyframe(c + (l - c) * 0.25f, 0.45f),
            new Keyframe(c + (l - c) * 0.6f, 0.18f),
            new Keyframe(l, 0.06f),
            new Keyframe(1f, 0f));
        for (int i = 0; i < curva.length; i++) curva.SmoothTangents(i, 0f);
        return curva;
    }

    static float EscalaGranja()
    {
        var raiz = RaizGranja.Instance;
        float s = raiz != null ? raiz.transform.lossyScale.x : 0.5f;
        return s > 0.001f ? s : 0.5f;
    }

    void AjustarDistancias()
    {
        float s = EscalaGranja();
        if (Mathf.Abs(s - escalaAplicada) < 0.001f) return;
        escalaAplicada = s;
        fuente.minDistance = Cerca * s;
        fuente.maxDistance = Silencio * s;
    }

    // Distancia a la cámara en unidades de granja (grande si no hay cámara).
    float Distancia()
    {
        var cam = Camera.main;
        if (cam == null) return 99f;
        return Vector3.Distance(cam.transform.position, transform.position) / EscalaGranja();
    }

    bool EsElMasCercano(float d)
    {
        foreach (var otro in todos)
        {
            if (otro == this || otro.animal == null || !otro.animal.EnJuego) continue;
            if (otro.Distancia() < d) return false;
        }
        return true;
    }

    void Update()
    {
        if (animal == null || !animal.EnJuego || !ControladorGranja.GranjaColocada) return;
        if (Time.time < proximo) return;

        AjustarDistancias();   // la granja se puede agrandar o achicar con los dedos
        float d = Distancia();
        float cercania = Mathf.InverseLerp(Lejos, Cerca, d);   // 0 lejos, 1 pegado
        bool prioridad = saltarGlobal || (d < 0.6f && EsElMasCercano(d));

        if (!prioridad && Time.time < proximoGlobal)
        {
            proximo = Time.time + Random.Range(0.8f, 2.5f);
            return;
        }

        saltarGlobal = false;
        float largo = Decir();
        if (largo > 0f) proximoGlobal = Mathf.Max(proximoGlobal, Time.time + largo * 0.5f + 0.5f);

        // Cerca habla bastante más seguido; lejos, más espaciado.
        proximo = Time.time + Intervalo() * Mathf.Lerp(1.4f, 0.35f, cercania);
    }

    // Al comprarlo o nacer: dice algo enseguida.
    public void DecirPronto()
    {
        proximo = Time.time + 0.4f;
        saltarGlobal = true;
    }

    // Devuelve la duración del clip (0 si no había sonido).
    float Decir()
    {
        float nivel = Ajustes.FactorAnimales;
        if (nivel <= 0f) return 0f;
        Animal tipo = animal.TipoAnimal;
        bool cria = !animal.EsAdulto;

        string carpeta;
        float tono = 1f, volumen = 1f;
        if (cria && (tipo == Animal.Gallina || tipo == Animal.Gallo)) carpeta = "Pollito";
        else
        {
            carpeta = AnimalDatos.Titulo(tipo);
            if (cria) { tono = 1.3f; volumen = 0.8f; }
        }

        AudioClip clip = CatalogoSonidos.Azar("Animales/" + carpeta);
        if (clip == null) return 0f;

        fuente.pitch = tono * Random.Range(0.96f, 1.04f);
        fuente.PlayOneShot(clip, volumen * nivel);
        return clip.length / fuente.pitch;
    }

    // Segundos base entre una voz y la siguiente, según la especie.
    float Intervalo()
    {
        if (!animal.EsAdulto) return Random.Range(5f, 10f);

        switch (animal.TipoAnimal)
        {
            case Animal.Gallo: return Random.Range(18f, 35f);
            case Animal.Gallina: return Random.Range(7f, 15f);
            case Animal.Cuy: return Random.Range(7f, 14f);
            case Animal.Cerdo: return Random.Range(8f, 16f);
            case Animal.Llama: return Random.Range(10f, 20f);
            case Animal.Vaca: return Random.Range(10f, 20f);
            case Animal.Toro: return Random.Range(14f, 26f);
            default: return Random.Range(10f, 20f);
        }
    }
}
