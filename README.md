# FilaVirtual

Aplicación móvil en **.NET MAUI Blazor Hybrid** y **ASP.NET Core Web API** (.NET 10) para la gestión de una fila virtual con atención normal y preferencial.

## Estructura de la solución

- **`FilaVirtual.Domain`**: lógica de negocio y reglas (R1 a R6).
- **`FilaVirtual.Api`**: API REST con datos iniciales en memoria, Swagger y archivo `.http`.
- **`FilaVirtual`**: app cliente en .NET MAUI Blazor Hybrid.
- **`FilaVirtual.Tests`**: pruebas unitarias con xUnit.

## Datos iniciales

- **Servicios**: `Caja` (3 puestos abiertos) y `Servicio al cliente` (1 puesto abierto), ambos con historial de duraciones de ejemplo para calcular el estimado desde el inicio.
- **Clientes de prueba**: Ana Gómez, Carlos Ruiz, María López, Pedro Díaz y Sofía Torres.

## Cómo ejecutar

1. Abrir `FilaVirtual.slnx` en Visual Studio.
2. Configurar **Proyectos de inicio múltiples**:
   - `FilaVirtual.Api` → **Iniciar** (perfil `http`, puerto `5213`).
   - `FilaVirtual` → **Iniciar** (Windows Machine).
3. Al iniciar, la API abre Swagger en `http://localhost:5213/swagger` para que el operador pueda llamar al siguiente, finalizar atención, marcar ausente o cambiar los puestos abiertos (también se puede usar `FilaVirtual.Api/FilaVirtual.Api.http`).
4. Para ejecutar las pruebas unitarias:
   ```powershell
   dotnet test
   ```

## Simulación de usuario

No hay autenticación real. En la pantalla principal de la app se selecciona uno de los clientes de prueba desde un `<select>` y las peticiones envían ese `clienteId` para tomar, consultar, reactivar o cancelar turnos.

## Qué se comportaría distinto en un teléfono real frente a Windows

- **Dirección de red y HTTPS:** en Windows la app consume `http://localhost:5213/`. En un emulador Android apunta a `http://10.0.2.2:5213/`, y en un teléfono físico necesitaría la IP de la red local o una URL pública con HTTPS (o habilitar tráfico en texto plano en `AndroidManifest.xml`).
- **Segundo plano:** en Windows la ventana sigue viva al minimizarla y el temporizador cada 5 segundos continúa ejecutándose; en Android/iOS el sistema operativo suspende o cierra la app en segundo plano, por lo que al volver a abrirla es indispensable la recarga en `Window.Resumed` para mostrar el estado actual (por ejemplo, «¡Te llamaron! Hace 2 minuto(s)»).
- **Cambios de conectividad:** en un dispositivo móvil real pueden ocurrir cortes de señal o cambios entre Wi-Fi y datos móviles; la app muestra el error de red si falla la consulta y vuelve a sincronizarse automáticamente al recuperar conexión o regresar a primer plano.

## Cómo implementaría las notificaciones push (app cerrada)

1. Agregar **Firebase Cloud Messaging (FCM)** en el proyecto MAUI (por ejemplo con `Plugin.Firebase.CloudMessaging`, usando APNs por debajo en iOS).
2. Al seleccionar el cliente en la app, solicitar permiso de notificaciones, obtener el *device token* del dispositivo y enviarlo a un endpoint de la API (ej. `POST /api/dispositivos`) para asociarlo al `clienteId`.
3. Cuando el operador llama al siguiente turno (`POST /api/operador/{servicioId}/llamar-siguiente`), además de cambiar el estado del turno a `Llamado`, el backend enviaría la notificación push usando el SDK de Firebase Admin al token registrado de ese cliente con el código del turno y el servicio, despertando el teléfono aunque la app esté cerrada.
