# Training App

[English](./README.md) | **Español**

Aplicación multiplataforma de entrenamiento personal desarrollada en C# y .NET MAUI para Android y Windows. Permite estructurar rutinas por series, repeticiones o tiempo, ejecutar sesiones guiadas con cronómetro y descansos configurables, consultar demostraciones animadas sin conexión y compartir rutinas entre dispositivos mediante códigos QR.

## Capturas de pantalla

| Bienvenida | Rutinas y caché sin conexión | Entrenamiento en curso |
| :---: | :---: | :---: |
| <img src="./assets/screenshots/es/welcome.png" width="250" alt="Pantalla de bienvenida" /> | <img src="./assets/screenshots/es/home.png" width="250" alt="Pantalla principal de rutinas" /> | <img src="./assets/screenshots/es/workout.png" width="250" alt="Sesión de entrenamiento activa" /> |

| Compartir rutina por QR | Idioma y alertas de sonido |
| :---: | :---: |
| <img src="./assets/screenshots/es/qr-share.png" width="250" alt="Pantalla para compartir código QR" /> | <img src="./assets/screenshots/es/settings.png" width="250" alt="Pantalla de ajustes" /> |

## Contexto del proyecto

La primera versión de este proyecto se desarrolló durante el semestre B-2024 como entrega final de la asignatura Programación 2 de Ingeniería de Sistemas en la Universidad de los Andes (ULA). En 2026 retomé el código base con apoyo de herramientas de inteligencia artificial para corregir fallos de la entrega original, migrar la aplicación a .NET 10 e incorporar funciones nuevas como el catálogo local bilingüe, las alertas sonoras personalizables y el intercambio de rutinas por QR.

## Funcionalidades principales

- Creación, edición y respaldo local de rutinas con series, repeticiones o intervalos de tiempo configurables por ejercicio.
- Catálogo integrado con demostraciones en GIF y caché local para entrenar sin conexión a internet.
- Ejecución interactiva del entrenamiento con control de series, temporizador de descanso, extensión rápida de tiempo (`+15s`) y avisos sonoros configurables.
- Intercambio de rutinas entre usuarios mediante generación y lectura de códigos QR (por cámara o desde una imagen guardada) y enlaces de texto comprimidos.
- Interfaz disponible en español e inglés con cambio de idioma en tiempo real.

## Tecnologías

- C# 13 y .NET 10 MAUI (`net10.0-android`, `net10.0-windows10.0.19041.0`)
- QRCoder, SkiaSharp y ZXing.Net.Maui para generación y lectura de códigos QR
- Plugin.Maui.Audio para reproducción de alertas de fin de descanso
- CsvHelper y `System.Text.Json` para persistencia local y carga de catálogos

## Instalación

### En Android mediante APK

1. Descarga el archivo `.apk` más reciente desde la sección **Releases** del repositorio.
2. Ábrelo desde el navegador o el gestor de archivos en un teléfono con Android 5.0 (API 21) o superior.
3. Si Android lo solicita, habilita el permiso para instalar aplicaciones de orígenes desconocidos y completa la instalación.

### Desde el código fuente

#### Requisitos previos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Carga de trabajo de .NET MAUI instalada desde la terminal:
  ```bash
  dotnet workload install maui
  ```
- Visual Studio 2022 (17.14+) o Visual Studio 2026 con la carga de trabajo de desarrollo multiplataforma .NET MAUI (incluye OpenJDK y Android SDK).
- Para Android: Android SDK (API 36) y un emulador o teléfono con depuración por USB activa.
- Para Windows: Windows 10 compilación 17763 o superior. El proyecto corre en modo desempaquetado (`WindowsPackageType=None`), por lo que no pide certificados MSIX.

#### Clonar y ejecutar

1. Clona el repositorio y restaura los paquetes:
   ```bash
   git clone https://github.com/Kiwiezzz/TrainingApp.git
   cd TrainingApp
   dotnet restore
   ```

2. Ejecuta la aplicación desde la terminal según tu plataforma:

   En Windows:
   ```bash
   dotnet build -t:Run -f net10.0-windows10.0.19041.0
   ```

   En Android (con un emulador o dispositivo conectado por ADB):
   ```bash
   dotnet build -t:Run -f net10.0-android
   ```

   También puedes abrir `TrainingApp.sln` en Visual Studio, elegir el destino de depuración y presionar `F5`.

#### Compilar APK de distribución

Para generar el paquete firmado para dispositivos Android (`arm64`):

```bash
dotnet publish -f net10.0-android -c Release -p:AndroidPackageFormat=apk -p:RuntimeIdentifiers=android-arm64
```

El instalador queda en `bin/Release/net10.0-android/publish/com.ulaprojects.training-Signed.apk`.

## Créditos

La entrega académica original del semestre B-2024 en la Universidad de los Andes se desarrolló en equipo junto a compañeros de la asignatura Programación 2. Este repositorio recoge la actualización y ampliación independiente realizada en 2026 para portafolio.
