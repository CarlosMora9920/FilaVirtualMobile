# Respuestas

## 1. Actualizar la app: compara consulta periódica (polling), SignalR y notificaciones push, pensando en batería, datos y app en segundo plano. ¿Qué eliges y cómo degradas cuando falla?

Con el fin de optimizar la batería y los recursos de red, se selecciona el uso de notificaciones push, ya que los dispositivos móviles están diseñados para gestionarlas de forma eficiente y con un consumo moderado en segundo plano. Si bien existen alternativas como el polling (fácil de implementar, pero con alto consumo de batería y red por sus consultas constantes) o SignalR (inmediato y sin peticiones vacías, pero costoso en batería por mantener un socket abierto y complejo de reconectar si cae la señal), las push resultan más equilibradas.

No obstante, se deben considerar sus limitaciones: dependen de terceros y de los permisos del usuario, no garantizan entrega al segundo y no son prácticas para actualizar cada cambio de posición en pantalla. Por ello, si las notificaciones push fallan o no hay permisos ni señal, el sistema guardará la información en caché local, se degradará a polling periódico mientras la app esté abierta y realizará una consulta HTTP inmediata al volver a primer plano para sincronizar el estado real desde el servidor.

---

## 2. Dos operadores presionan «llamar al siguiente» al mismo tiempo. ¿Cómo evitas que llamen al mismo cliente?

Para que no llamen al mismo cliente, manejaría la concurrencia directo en PostgreSQL usando concurrencia optimista: al actualizar el turno a «Llamado» verifico que siga «Esperando». Si otro operador lo tomó milisegundos antes, la BD no actualiza nada y mi API reintenta automáticamente con el siguiente turno. Descarto bloquear en memoria porque falla si escalamos a varios servidores, y descarto el bloqueo pesimista (`FOR UPDATE`) para no retener bloqueos en la tabla ni depender de SQL nativo. El costo de esta opción es tener que manejar la lógica de reintentos cuando haya choques.

---

## 3. ¿Por qué un promedio simple puede engañar (por ejemplo, una atención atípica de 40 minutos)? Propón algo mejor y di qué muestras cuando no hay datos.

Un promedio simple engaña porque basta una sola atención atípica para dañarlo: si la mayoría tarda unos 5 minutos pero alguien dura 40, el promedio se dispara y los que están esperando terminan creyendo que falta mucho más de lo real. En vez de dejar un tiempo fijo de «15 minutos», funciona mejor sacar la mediana de las últimas 15 atenciones y dividirla entre los puestos abiertos (o hacer un promedio quitando el dato más alto y el más bajo), sabiendo que la mediana se demora un poco más en reflejar el cambio si la fila de verdad se pone lenta. Cuando todavía no hay datos suficientes, es mejor no inventar ningún minuto mínimo: solo mostrar «Calculando...» o «Sin estimado aún» junto con la posición en la fila hasta que se junten al menos unas 3 atenciones reales.

---

## 4. Alguien saca turnos con 50 cuentas o se marca como preferencial sin serlo. ¿Qué medidas técnicas y de proceso propones?

Poner una llave única por cédula en la base de datos solo evita que repitan el mismo número, pero no sirve si alguien se inventa 50 cédulas distintas o mete un bot. Para frenarlo en la parte técnica toca pedir verificación por celular (un código por SMS/OTP) y limitar cuántas peticiones se pueden hacer desde el mismo dispositivo o IP; además, para evitar los falsos preferenciales se puede validar la edad si tenemos la fecha de nacimiento o darle al operador una opción para marcarlo y bloquearle esa prioridad después. Ya en la sede, lo más práctico es pedir la cédula física en ventanilla —si no coincide no se atiende—, suspender temporalmente a los que sacan turno y no llegan, y si alguien se marcó como preferencial sin serlo, bajarlo al final de la fila normal. Claro que eso tiene su costo: al cliente honesto le toca dar un par de pasos extra (esperar el código y mostrar el documento) y al operador le suma algo más de trabajo y posibles roces cuando le toca revisar en ventanilla.
