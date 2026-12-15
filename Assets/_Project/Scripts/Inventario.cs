using System.Collections.Generic;
using UnityEngine;

// Todo lo que el jugador puede guardar en el granero. Los nuevos van al final (el orden del granero se guarda
// con estos números).
public enum ItemInv
{
    SemillaTomate, SemillaMaiz, SemillaArroz, SemillaPapa,
    Tomate, Maiz, Arroz, Papa,
    Huevo, Lana, Leche, SemillaLegendaria, Heno
}

// Datos del inventario para el HUD (inventario rápido) y el granero: cantidades, nombres, íconos y orden.
public static class Inventario
{
    public const int Casillas = 6;          // casillas del inventario rápido
    public const int CasillasSemillas = 4;  // las primeras, reservadas para semillas

    static readonly ItemInv[] todos = (ItemInv[])System.Enum.GetValues(typeof(ItemInv));
    public static IReadOnlyList<ItemInv> Todos => todos;

    public static bool EsSemilla(ItemInv i) { return i <= ItemInv.SemillaPapa; }

    public static bool EsCultivo(ItemInv i, out Cultivo c)
    {
        if (i <= ItemInv.SemillaPapa) { c = (Cultivo)(int)i; return true; }
        if (i <= ItemInv.Papa) { c = (Cultivo)((int)i - (int)ItemInv.Tomate); return true; }
        c = Cultivo.Tomate;
        return false;
    }

    public static ItemInv SemillaDe(Cultivo c) { return (ItemInv)(int)c; }

    public static int Cantidad(EstadoJuego j, ItemInv i)
    {
        if (j == null) return 0;
        if (EsCultivo(i, out Cultivo c)) return EsSemilla(i) ? j.Semillas(c) : j.Cosecha(c);
        switch (i)
        {
            case ItemInv.Huevo: return j.Huevos;
            case ItemInv.Lana: return j.Lana;
            case ItemInv.Leche: return j.Leche;
            case ItemInv.SemillaLegendaria: return j.SemillasLegendarias;
            case ItemInv.Heno: return j.Heno;
            default: return 0;
        }
    }

    public static string Nombre(ItemInv i)
    {
        if (EsCultivo(i, out Cultivo c))
            return EsSemilla(i) ? "Semillas de " + CultivoDatos.Nombre(c) : CultivoDatos.TituloPlural(c);
        switch (i)
        {
            case ItemInv.Huevo: return "Huevos";
            case ItemInv.Lana: return "Lana";
            case ItemInv.Leche: return "Leche";
            case ItemInv.SemillaLegendaria: return "Semilla legendaria";
            case ItemInv.Heno: return "Heno";
            default: return i.ToString();
        }
    }

    static readonly string[] archivos =
    {
        "semilla_tomate", "semilla_maiz", "semilla_arroz", "semilla_papa",
        "tomate", "maiz", "arroz", "papa",
        "huevo", "lana", "leche", "semilla_legendaria", "heno"
    };

    public static Sprite Icono(ItemInv i) { return EstiloUI.Item(archivos[(int)i]); }

    // Inventario rápido: hasta 4 semillas (de la que más tienes a la que menos) y luego cosechas y productos
    // de animales, también de mayor a menor. Si falta de un grupo, el otro ocupa su lugar. El heno no entra:
    // tiene su propio botón.
    public static List<ItemInv> Rapido(EstadoJuego j)
    {
        var semillas = Ordenados(j, true);
        var productos = Ordenados(j, false);
        var lista = new List<ItemInv>(Casillas);

        int s = 0, p = 0;
        while (lista.Count < CasillasSemillas && s < semillas.Count) lista.Add(semillas[s++]);
        while (lista.Count < Casillas && p < productos.Count) lista.Add(productos[p++]);
        while (lista.Count < Casillas && s < semillas.Count) lista.Add(semillas[s++]);
        return lista;
    }

    // Orden por defecto del granero: semillas y luego productos (cada grupo de mayor a menor) y el heno al final.
    public static List<ItemInv> OrdenPorDefecto(EstadoJuego j)
    {
        var lista = Ordenados(j, true);
        lista.AddRange(Ordenados(j, false));
        if (Cantidad(j, ItemInv.Heno) > 0) lista.Add(ItemInv.Heno);
        return lista;
    }

    static List<ItemInv> Ordenados(EstadoJuego j, bool semillas)
    {
        var lista = new List<ItemInv>();
        foreach (var i in todos)
        {
            if (i == ItemInv.Heno || EsSemilla(i) != semillas) continue;
            if (Cantidad(j, i) > 0) lista.Add(i);
        }
        // Orden estable: a igual cantidad, se respeta el orden del enum.
        lista.Sort((a, b) =>
        {
            int d = Cantidad(j, b).CompareTo(Cantidad(j, a));
            return d != 0 ? d : ((int)a).CompareTo((int)b);
        });
        return lista;
    }

    // ---------- Orden del granero (el jugador lo acomoda a su gusto) ----------

    // Lo que hay en el granero, en el orden que dejó el jugador. Lo nuevo se añade al final según el orden por defecto.
    public static List<ItemInv> Granero(EstadoJuego j)
    {
        var resultado = new List<ItemInv>();
        var guardado = j != null ? j.OrdenGranero : null;
        if (guardado != null)
            foreach (int v in guardado)
            {
                if (v < 0 || v >= todos.Length) continue;
                var i = (ItemInv)v;
                if (Cantidad(j, i) > 0 && !resultado.Contains(i)) resultado.Add(i);
            }
        foreach (var i in OrdenPorDefecto(j))
            if (!resultado.Contains(i)) resultado.Add(i);
        return resultado;
    }

    // Intercambia dos elementos del granero y guarda el orden.
    public static void Intercambiar(EstadoJuego j, List<ItemInv> orden, int a, int b)
    {
        if (j == null || a < 0 || b < 0 || a >= orden.Count || b >= orden.Count || a == b) return;
        var tmp = orden[a]; orden[a] = orden[b]; orden[b] = tmp;

        // Se guarda el orden completo, incluidos los que ahora están en cero (para que vuelvan a su sitio).
        var completo = new List<int>();
        foreach (var i in orden) completo.Add((int)i);
        if (j.OrdenGranero != null)
            foreach (int v in j.OrdenGranero)
                if (!completo.Contains(v)) completo.Add(v);
        j.FijarOrdenGranero(completo.ToArray());
    }
}
