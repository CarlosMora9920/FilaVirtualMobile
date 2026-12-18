using FilaVirtual.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace FilaVirtual.Domain
{
    public class ServicioFila
    {
        private readonly List<Turno> _turnos = new();
        private readonly List<TimeSpan> _historialDuraciones = new();
        private readonly TimeProvider _timeProvider;
        private long _secuenciaOrden = 0;
        private int _contadorCodigo = 0;
        private int _preferencialesSeguidos = 0;

        public const int MaxHistorialParaEstimado = 10;
        public static readonly TimeSpan TiempoGraciaAusencia = TimeSpan.FromMinutes(3);

        public string Id { get; }
        public string Nombre { get; }
        public string Prefijo { get; }
        public int PuestosAbiertos { get; private set; }

        public IReadOnlyList<Turno> Turnos => _turnos;
        public IReadOnlyList<TimeSpan> HistorialDuraciones => _historialDuraciones;

        public ServicioFila(string id,string nombre, string prefijo,int puestosAbiertos,IEnumerable<TimeSpan>? historialInicial = null, TimeProvider? timeProvider = null)
        {
            if (puestosAbiertos < 0) throw new ArgumentOutOfRangeException(nameof(puestosAbiertos));

            Id = id;
            Nombre = nombre;
            Prefijo = prefijo;
            PuestosAbiertos = puestosAbiertos;
            _timeProvider = timeProvider ?? TimeProvider.System;

            if (historialInicial != null)
                _historialDuraciones.AddRange(historialInicial);
        }

        public void CambiarPuestosAbiertos(int nuevosPuestos)
        {
            if (nuevosPuestos < 0)
                throw new InvalidOperationException("El número de puestos abiertos no puede ser negativo.");
            PuestosAbiertos = nuevosPuestos;
        }

        // R1: máximo un turno activo por cliente en este servicio
        public Turno TomarTurno(Cliente cliente, TipoTurno tipo)
        {
            ActualizarAusenciasPorTiempo();

            if (_turnos.Any(t => t.ClienteId == cliente.Id && t.EstaActivo))
                throw new InvalidOperationException($"El cliente {cliente.Nombre} ya tiene un turno activo en {Nombre}.");

            var ahora = _timeProvider.GetUtcNow();
            var numero = ++_contadorCodigo;
            var sufijo = tipo == TipoTurno.Preferencial ? "P" : "N";

            var turno = new Turno
            {
                Codigo = $"{Prefijo}-{sufijo}{numero:00}",
                ServicioId = Id,
                ClienteId = cliente.Id,
                ClienteNombre = cliente.Nombre,
                Tipo = tipo,
                Estado = EstadoTurno.EnEspera,
                OrdenEnFila = ++_secuenciaOrden,
                CreadoEn = ahora
            };

            _turnos.Add(turno);
            return turno;
        }

        // R2: Preferenciales primero; tras 2 preferenciales seguidos, si hay normal esperando, pasa 1 normal
        public Turno? LlamarSiguiente()
        {
            ActualizarAusenciasPorTiempo();

            var enEspera = _turnos
                .Where(t => t.Estado == EstadoTurno.EnEspera)
                .OrderBy(t => t.OrdenEnFila)
                .ToList();

            var siguiente = SeleccionarSiguiente(enEspera, _preferencialesSeguidos, out var nuevoContadorPref);
            if (siguiente is null)
                return null;

            _preferencialesSeguidos = nuevoContadorPref;
            siguiente.Estado = EstadoTurno.Llamado;
            siguiente.LlamadoEn = _timeProvider.GetUtcNow();
            return siguiente;
        }

        private static Turno? SeleccionarSiguiente(List<Turno> enEspera, int preferencialesSeguidos, out int nuevoContador)
        {
            var primerPref = enEspera.FirstOrDefault(t => t.Tipo == TipoTurno.Preferencial);
            var primerNorm = enEspera.FirstOrDefault(t => t.Tipo == TipoTurno.Normal);

            if (preferencialesSeguidos >= 2 && primerNorm is not null)
            {
                nuevoContador = 0;
                return primerNorm;
            }

            if (primerPref is not null)
            {
                nuevoContador = preferencialesSeguidos + 1;
                return primerPref;
            }

            if (primerNorm is not null)
            {
                nuevoContador = 0;
                return primerNorm;
            }

            nuevoContador = preferencialesSeguidos;
            return null;
        }

        public Turno FinalizarAtencion(Guid turnoId)
        {
            var turno = ObtenerTurno(turnoId);
            if (turno.Estado != EstadoTurno.Llamado)
                throw new InvalidOperationException("Solo se puede finalizar un turno que esté en estado Llamado.");

            var ahora = _timeProvider.GetUtcNow();
            turno.Estado = EstadoTurno.Finalizado;
            turno.FinalizadoEn = ahora;

            if (turno.LlamadoEn.HasValue)
            {
                var duracion = ahora - turno.LlamadoEn.Value;
                if (duracion > TimeSpan.Zero)
                    _historialDuraciones.Add(duracion);
            }

            return turno;
        }

        // R4: Marcar ausente manual o automático tras 3 minutos
        public Turno MarcarAusente(Guid turnoId)
        {
            var turno = ObtenerTurno(turnoId);
            if (turno.Estado != EstadoTurno.Llamado)
                throw new InvalidOperationException("Solo se puede marcar ausente un turno que fue llamado.");

            turno.Estado = EstadoTurno.Ausente;
            return turno;
        }

        public void ActualizarAusenciasPorTiempo()
        {
            var ahora = _timeProvider.GetUtcNow();
            foreach (var turno in _turnos.Where(t => t.Estado == EstadoTurno.Llamado && t.LlamadoEn.HasValue))
            {
                if (ahora - turno.LlamadoEn!.Value >= TiempoGraciaAusencia)
                    turno.Estado = EstadoTurno.Ausente;
            }
        }

        // R4: Reactivar una sola vez y pasa al final de la fila
        public Turno ReactivarTurno(Guid turnoId)
        {
            ActualizarAusenciasPorTiempo();
            var turno = ObtenerTurno(turnoId);

            if (turno.Estado != EstadoTurno.Ausente)
                throw new InvalidOperationException("Solo se puede reactivar un turno en estado Ausente.");

            if (turno.VecesReactivado >= 1)
                throw new InvalidOperationException("El turno ya fue reactivado una vez; no puede reactivarse de nuevo.");

            turno.VecesReactivado++;
            turno.Estado = EstadoTurno.EnEspera;
            turno.LlamadoEn = null;
            turno.OrdenEnFila = ++_secuenciaOrden;
            return turno;
        }

        // R6: Cancelar turno
        public Turno CancelarTurno(Guid turnoId)
        {
            ActualizarAusenciasPorTiempo();
            var turno = ObtenerTurno(turnoId);

            if (!turno.EstaActivo)
                throw new InvalidOperationException("El turno ya no está activo y no puede cancelarse.");

            turno.Estado = EstadoTurno.Cancelado;
            return turno;
        }

        // R3: Posición real según R2 y estimado basado en historial + puestos abiertos
        public (int? Posicion, TimeSpan? Estimado) ObtenerPosicionYEstimado(Guid turnoId)
        {
            ActualizarAusenciasPorTiempo();
            var turno = ObtenerTurno(turnoId);

            if (turno.Estado != EstadoTurno.EnEspera)
                return (null, null);

            var restantes = _turnos
                .Where(t => t.Estado == EstadoTurno.EnEspera)
                .OrderBy(t => t.OrdenEnFila)
                .ToList();

            int contadorSimulado = _preferencialesSeguidos;
            int posicion = 0;

            while (restantes.Count > 0)
            {
                var elegido = SeleccionarSiguiente(restantes, contadorSimulado, out contadorSimulado);
                if (elegido is null) break;

                posicion++;
                if (elegido.Id == turno.Id)
                    break;

                restantes.Remove(elegido);
            }

            if (posicion == 0)
                return (null, null);

            if (_historialDuraciones.Count == 0 || PuestosAbiertos <= 0)
                return (posicion, null);

            var promedioSegundos = _historialDuraciones
                .TakeLast(MaxHistorialParaEstimado)
                .Average(d => d.TotalSeconds);

            var turnosDelante = posicion - 1;
            var estimadoSegundos = (turnosDelante / (double)PuestosAbiertos) * promedioSegundos;
            return (posicion, TimeSpan.FromSeconds(Math.Ceiling(estimadoSegundos)));
        }

        private Turno ObtenerTurno(Guid turnoId) =>
            _turnos.FirstOrDefault(t => t.Id == turnoId)
            ?? throw new KeyNotFoundException("Turno no encontrado.");


    }
}
