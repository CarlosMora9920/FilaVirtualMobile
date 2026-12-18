# Revisión de código — Hallazgos y mejoras propuestas

## 1. Falta control de concurrencia en `LlamarSiguiente` (Crítico)
Se lee la fila, se toma el primero y se guarda en BD sin transacción, bloqueo ni concurrencia optimista. Si dos operadores le dan a «llamar al siguiente» al mismo tiempo, ambos leen el mismo turno y llaman al mismo cliente a dos ventanillas distintas. Toca meterlo en una transacción usando concurrencia optimista (por ejemplo `ConcurrencyToken`/`xmin` o un `UPDATE` condicional `WHERE Estado = 'Esperando'`) con reintento, o bien usar `FOR UPDATE SKIP LOCKED` en PostgreSQL.

## 2. No se cumple la regla 2x1 (R2) en `LlamarSiguiente` (Crítico / Alto)
Actualmente solo ordena por `OrderByDescending(t => t.Preferencial).ThenBy(t => t.Id)`. En hora pico, si no dejan de llegar turnos preferenciales, los clientes normales se quedan esperando indefinidamente. Hay que llevar un contador de preferenciales seguidos llamados en ese servicio: cuando ya vayan 2 consecutivos y haya normales esperando, se llama al siguiente normal y se reinicia el contador.

## 3. `espera.First()` revienta cuando la fila está vacía (Alto)
Se llama a `.First()` sin revisar si la lista trae registros. Si el operador presiona «llamar siguiente» y no hay nadie esperando, se dispara un `InvalidOperationException` y la API devuelve error 500. Basta con cambiarlo a `FirstOrDefault()` y, si viene en `null`, devolver una respuesta controlada (como `null` o `204 No Content`).

## 4. `MinutosEstimados` usa un valor fijo `* 5` (Alto)
Multiplicar por 5 minutos fijos incumple la regla R3. Si Caja tiene 3 puestos abiertos o si en realidad las atenciones se están demorando 15 minutos, el cliente termina viendo un tiempo irreal. Es mejor calcular la duración con las últimas atenciones reales (por ejemplo, la mediana) y dividirla entre los puestos abiertos; si todavía no hay historial, mostrar «sin estimado».

## 5. Contar con `t.Id < turno.Id` en `MinutosEstimados` da posiciones falsas (Medio-Alto)
Esta validación asume que el orden de atención siempre coincide con el `Id` autoincremental, y falla en dos casos: un turno reactivado (R4) se manda al final de la fila pero mantiene su `Id` viejo y pequeño (le mostrará 0 personas delante), y un preferencial que llegó después (con `Id` mayor) pasa antes que un normal, así que el normal ve menos gente delante de la que realmente tiene. Se arregla con un campo de orden o fecha de encolado que se actualice al reactivar, aplicando la misma lógica 2x1 al contar quién va delante.

## 6. `.ToList()` trae toda la fila a memoria en `LlamarSiguiente` (Medio)
Se materializa toda la consulta con `.ToList()` solo para luego sacar el primero, y además todo está síncrono. Con miles de turnos en espera eso carga filas innecesarias en memoria y bloquea hilos del servidor en cada llamado. Conviene usar `FirstOrDefaultAsync()` directo sobre el `IQueryable` (para que SQL haga `LIMIT 1`) y pasar el resto a métodos asíncronos (`SaveChangesAsync`, `CountAsync`).

## 7. Uso de `DateTime.Now` en vez de `DateTime.UtcNow` (Medio-Bajo)
`LlamadoEn = DateTime.Now` guarda la hora local del servidor. En PostgreSQL (`timestamptz` con Npgsql), enviar `DateTimeKind.Local` puede lanzar excepción, y además si el servidor cambia de zona horaria o aplica horario de verano se desconfigura el cálculo de los 3 minutos de tolerancia (R4). Lo más sano es estandarizar todo con `DateTime.UtcNow` (o `DateTimeOffset.UtcNow`).

## 8. Estados quemados como *magic strings* (Menor)
Usar textos sueltos como `"Esperando"` o `"Llamado"` es riesgoso porque un simple error de digitación en otro lado (por ejemplo `"esperando"` en minúscula) deja turnos invisibles sin que el compilador avise. Mejor pasarlos a un `enum EstadoTurno` o a constantes centralizadas.
