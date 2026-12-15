<div align="center">

<img src="docs/portada.jpg" alt="La Chacra de Cholin: la granja con sus cultivos, animales y edificios, y Cholin dando la bienvenida" width="100%">

# La Chacra de Cholin

**Juego de granja en realidad aumentada para celulares Android**

Ganas en un sorteo la chacra abandonada de Cholin y la levantas con tu trabajo:<br>
siembras, riegas, cosechas, crías animales y entregas pedidos, sobre tu propia mesa.

![Unity](https://img.shields.io/badge/Unity-6000.3.26f1-000000?logo=unity&logoColor=white)
![Android](https://img.shields.io/badge/Android-ARCore-3DDC84?logo=android&logoColor=white)
![AR Foundation](https://img.shields.io/badge/AR%20Foundation-6.3.5-1f6feb)
![URP](https://img.shields.io/badge/Render-URP%2017.3-555555)
![Offline](https://img.shields.io/badge/Juego-sin%20Internet-8a5a00)

</div>

---

## Contenido

- [Sobre el juego](#sobre-el-juego)
- [Cómo se juega](#cómo-se-juega)
- [Instalar el APK](#instalar-el-apk)
- [Abrir el proyecto en Unity](#abrir-el-proyecto-en-unity)
- [Compilar para Android](#compilar-para-android)
- [Estructura del repositorio](#estructura-del-repositorio)
- [Créditos](#créditos)
- [Equipo](#equipo)

## Sobre el juego

La granja aparece anclada a una mesa o al piso. Para cuidarla te mueves de verdad alrededor de ella, y la luz y los sonidos siguen la **hora real** del celular. Se juega en sesiones cortas, con una sola mano y **sin conexión**: la partida se guarda en el propio teléfono.

| | Qué hay |
|---|---|
| 🌱 **Huerto** | Choclo, tomate, papa y arroz. Se siembra, se riega con agua del pozo y se cosecha. |
| 🐔 **Animales** | Gallinas, gallos y pollitos; cuyes; cerdos; llamas; vacas y toro. Comen, se reproducen y dan huevos, lana o leche. |
| 📦 **Pedidos** | La caja de entregas pide productos. Sin temporizador y sin castigo si no los cumples. |
| 🛒 **Tienda** | Vender, semillas, bonus, edificios (criadero de cuy, ampliación, corrales, espantapájaros y silo) y animales. |
| 🏚️ **Granero** | Almacén de lo que cosechas y recoges. |
| 🔊 **Sensaciones** | Sonido 3D de cada animal, música y ambiente según la hora, y vibración al recoger, entregar y comprar. |
| 💾 **Partidas** | Tres ranuras de guardado: juega varias chacras a la vez y cambia entre ellas desde la pausa. |

<table>
  <tr>
    <td width="50%"><img src="docs/huerto.jpg" alt="Huerto con arroz, tomate, papa y choclo listos para cosechar"></td>
    <td width="50%"><img src="docs/corrales.jpg" alt="Corrales de llamas, cerdos, vacas y toro"></td>
  </tr>
  <tr>
    <td align="center"><b>El huerto</b>: cuatro cultivos que crecen mientras juegas</td>
    <td align="center"><b>Los corrales</b>: llamas, cerdos, vacas y un toro</td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/patio.jpg" alt="Gallinas y gallo en el patio, junto al gallinero y el granero"></td>
    <td width="50%"><img src="docs/portada-sin-texto.jpg" alt="Vista completa de la chacra"></td>
  </tr>
  <tr>
    <td align="center"><b>El patio</b>: gallinas, gallo y pollitos junto al gallinero</td>
    <td align="center"><b>La chacra completa</b>, con todo lo que puedes comprar</td>
  </tr>
</table>

<p align="center">
  <img src="docs/captura-juego.jpg" alt="Pantallas del juego: la chacra, la tienda, el granero y las partidas" width="100%">
</p>

## Cómo se juega

1. Elige una de las 3 partidas (una vacía empieza con el tutorial).
2. Apunta la cámara al piso o a una mesa hasta que aparezca la superficie detectada y toca para colocar la chacra.
3. **Pellizca** con dos dedos para cambiar su tamaño y **gira** con dos dedos para rotarla. El botón **Reubicar** la vuelve a colocar.
4. Sigue a Cholin: llena el pozo para conseguir la llave del granero, siembra tus primeros choclos y cuida al pollito.
5. Toca la tierra para sembrar, las plantas para regar y cosechar, y los animales para alimentarlos y recoger lo que producen.
6. Entrega los productos en la caja y gasta tus monedas en la tienda.

> [!TIP]
> Juega con buena luz y sobre una superficie con textura (una mesa de madera, una alfombra). Las superficies lisas y brillantes le cuestan al rastreo de ARCore.

## Instalar el APK

1. Descarga el `.apk` de la sección [**Releases**](../../releases) del repositorio.
2. En el celular, permite instalar apps de origen desconocido para el navegador o el gestor de archivos.
3. Abre el `.apk` e instálalo. La primera vez el juego pide permiso de cámara.

**Requisitos del celular:** Android 7.1 o superior (API 25) y [compatible con ARCore](https://developers.google.com/ar/devices). Si falta *Google Play Services para RA*, Android lo instala la primera vez.

## Abrir el proyecto en Unity

### Requisitos

| Herramienta | Versión |
|---|---|
| Unity | **6000.3.26f1** (6.3 LTS) con *Android Build Support*, *OpenJDK* y *Android SDK & NDK Tools* |
| Editor de código | Visual Studio 2022 con la carga de trabajo *Desarrollo de juegos con Unity* |
| Control de versiones | Git y **Git LFS** (texturas, audio y modelos FBX van por LFS) |

### Pasos

```bash
git lfs install
git clone https://github.com/Sakura4Life/la-chacra-de-cholin.git
cd la-chacra-de-cholin
git lfs pull
```

1. En **Unity Hub → Add → Add project from disk**, elige la carpeta clonada.
2. Ábrelo con la versión **6000.3.26f1**. La primera importación tarda varios minutos.
3. En **Edit → Preferences → External Tools**, elige Visual Studio 2022.
4. Abre la escena `Assets/_Project/Scenes/Bootstrap.unity`.

> [!IMPORTANT]
> Clona en una ruta corta y sin tildes (por ejemplo `C:\Proyectos\`), fuera de OneDrive o del Escritorio sincronizado.

**Probar en el Editor:** pulsa Play. AR Foundation usa *XR Simulation*, así que puedes mover la cámara por un entorno simulado sin celular.


## Estructura del repositorio

```
Assets/
├── _Project/
│   ├── Scenes/        Bootstrap.unity (la única escena)
│   ├── Prefabs/       GranjaPlaceholder (la chacra completa)
│   ├── Scripts/       Lógica del juego en C#
│   ├── Modelos/       Modelos 3D por tipo (animales, cultivos, edificios, escenario)
│   ├── Materials/
│   └── Art/           Ícono de la app y licencia de la fuente Fredoka
├── Resources/
│   ├── Audio/         Música, ambiente, voces de animales y efectos
│   └── UI/            Fuente, iconos y dibujos de los productos
└── XR/                Configuración de ARCore y XR Simulation
docs/                  Portada, logo, ícono e imágenes del README
CREDITOS.md            Autores y licencias de los recursos de terceros
```

## Créditos

El juego usa modelos 3D, una fuente y sonidos de otros autores, con licencias CC0, CC BY y OFL. La lista completa, con enlaces y licencias, está en [**CREDITOS.md**](CREDITOS.md).
