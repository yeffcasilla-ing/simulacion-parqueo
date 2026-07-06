# Parqueo Simulation

Una simulación gráfica moderna de un sistema de parqueo automatizado desarrollada en .NET 8 con Windows Forms.

## Características

- **Simulación Automática**: Movimiento fluido de vehículos mediante animación por timers.
- **Interfaz Moderna**: Diseño limpio basado en Segoe UI con componentes visuales optimizados.
- **Generación Dinámica de Assets**: Los recursos gráficos se generan programáticamente al iniciar la aplicación.
- **Arquitectura Limpia**: Separación de responsabilidades entre UI, servicios y generación de recursos.

## Requisitos

- .NET 8 SDK
- Windows OS (Windows Forms)

## Cómo Ejecutar

1. Clona el repositorio.
2. Abre `Parqueo.sln` en Visual Studio 2022.
3. Presiona F5 para compilar y ejecutar.

## Arquitectura

El proyecto sigue una estructura modular:
- `Assets`: Almacena las imágenes generadas.
- `Forms`: Formularios de la aplicación.
- `Helpers`: Clases de utilidad como `AssetGenerator`.
- `Services`: Lógica de negocio y control de la simulación.

## Capturas
(Simulación visual de entrada de vehículo)

---
Desarrollado como prototipo funcional de sistema de gestión de estacionamiento.
