using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Ventanas modales (tienda, pausa, pedidos, granero, heno, alimentar, confirmar compra, nota del tutorial):
// mientras una está abierta, se dibuja encima de todo y una capa invisible detrás de ella atrapa cualquier otro
// toque. Así no se puede pulsar el HUD (pausa, foto, inventario...) ni tocar la granja (granero, parcelas,
// animales) ni girarla o escalarla con dos dedos hasta cerrarla. La última abierta queda encima.
// Uso: ModalVentana.Marcar(raizDeLaVentana) una vez al crearla; el resto es automático al activarla/desactivarla.
public class ModalVentana : MonoBehaviour
{
    const int OrdenBase = 100;

    static readonly List<ModalVentana> abiertas = new List<ModalVentana>();
    static int contador;
    static GameObject bloqueo;
    static Canvas canvasBloqueo;

    Canvas propio;
    int orden;

    // ¿Hay alguna ventana modal abierta? (lo consultan los gestos de la granja)
    public static bool HayAbierta
    {
        get
        {
            abiertas.RemoveAll(m => m == null);
            return abiertas.Count > 0;
        }
    }

    public static void Marcar(GameObject raiz)
    {
        if (raiz == null || raiz.GetComponent<ModalVentana>() != null) return;
        raiz.AddComponent<ModalVentana>();   // si ya está activa, Unity llama a OnEnable en este momento
    }

    void OnEnable()
    {
        if (abiertas.Contains(this)) return;
        orden = ++contador;
        abiertas.Add(this);

        if (propio == null)
        {
            propio = GetComponent<Canvas>();
            if (propio == null) propio = gameObject.AddComponent<Canvas>();
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
        }
        propio.overrideSorting = true;
        propio.sortingOrder = OrdenBase + orden * 2;
        EstiloUI.Restilizar(transform);   // esquinas y letra ya puestas en el primer fotograma (sin parpadeo)
        Actualizar(transform);
    }

    void OnDisable()
    {
        abiertas.Remove(this);
        Actualizar(transform);
    }

    void OnDestroy()
    {
        abiertas.Remove(this);
    }

    // Pone la capa que atrapa los toques justo debajo de la ventana de encima (o la quita si no queda ninguna).
    static void Actualizar(Transform alguien)
    {
        abiertas.RemoveAll(m => m == null);
        if (abiertas.Count == 0)
        {
            if (bloqueo != null) bloqueo.SetActive(false);
            contador = 0;
            return;
        }

        if (bloqueo == null)
        {
            var raizCanvas = alguien != null ? alguien.GetComponentInParent<Canvas>() : null;
            if (raizCanvas == null) return;
            raizCanvas = raizCanvas.rootCanvas;

            var rt = EstiloUI.Hijo("BloqueoToques", raizCanvas.transform);
            EstiloUI.Estirar(rt);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);   // invisible, pero recibe los toques
            img.raycastTarget = true;
            canvasBloqueo = rt.gameObject.AddComponent<Canvas>();
            rt.gameObject.AddComponent<GraphicRaycaster>();
            bloqueo = rt.gameObject;
        }

        int arriba = 0;
        foreach (var m in abiertas) arriba = Mathf.Max(arriba, m.orden);
        bloqueo.SetActive(true);
        canvasBloqueo.overrideSorting = true;
        canvasBloqueo.sortingOrder = OrdenBase + arriba * 2 - 1;
    }
}
