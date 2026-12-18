using FilaVirtual.Api.Models;
using FilaVirtual.Domain;
using FilaVirtual.Domain.Models;

namespace FilaVirtual.Api.Services
{
    public class FilaStore
    {
        private readonly object _sync = new();
        private readonly List<ServicioFila> _servicios = new();
        private readonly List<Cliente> _clientes = new()
        {
            new("cli-1", "Ana Gómez"),
            new("cli-2", "Carlos Ruiz"),
            new("cli-3", "María López"),
            new("cli-4", "Pedro Díaz"),
            new("cli-5", "Sofía Torres")
        };

        public FilaStore()
        {
            var histCaja = new[]
            {
            TimeSpan.FromMinutes(4),
            TimeSpan.FromMinutes(5),
            TimeSpan.FromMinutes(3),
            TimeSpan.FromMinutes(6)
        };

            var histSac = new[]
            {
            TimeSpan.FromMinutes(8),
            TimeSpan.FromMinutes(10),
            TimeSpan.FromMinutes(7)
        };

            _servicios.Add(new ServicioFila("caja", "Caja", "C", 3, histCaja));
            _servicios.Add(new ServicioFila("sac", "Servicio al cliente", "S", 1, histSac));
        }

        public IReadOnlyList<Cliente> ObtenerClientes() => _clientes;

        public IReadOnlyList<ServicioDto> ObtenerServicios()
        {
            lock (_sync)
            {
                foreach (var s in _servicios)
                    s.ActualizarAusenciasPorTiempo();

                return _servicios.Select(s => new ServicioDto(
                    s.Id,
                    s.Nombre,
                    s.PuestosAbiertos,
                    s.Turnos.Count(t => t.Estado == EstadoTurno.EnEspera))).ToList();
            }
        }

        public TurnoDto TomarTurno(TomarTurnoRequest req)
        {
            lock (_sync)
            {
                var servicio = BuscarServicio(req.ServicioId);
                var cliente = _clientes.FirstOrDefault(c => c.Id == req.ClienteId)
                    ?? throw new KeyNotFoundException("Cliente no encontrado.");

                var tipo = req.EsPreferencial ? TipoTurno.Preferencial : TipoTurno.Normal;
                var turno = servicio.TomarTurno(cliente, tipo);
                return A_Dto(servicio, turno);
            }
        }

        public IReadOnlyList<TurnoDto> ObtenerTurnosActivosDeCliente(string clienteId)
        {
            lock (_sync)
            {
                var lista = new List<TurnoDto>();
                foreach (var s in _servicios)
                {
                    s.ActualizarAusenciasPorTiempo();
                    foreach (var t in s.Turnos.Where(x => x.ClienteId == clienteId && x.EstaActivo))
                        lista.Add(A_Dto(s, t));
                }
                return lista;
            }
        }

        public TurnoDto ObtenerTurno(Guid turnoId)
        {
            lock (_sync)
            {
                var (servicio, turno) = BuscarTurno(turnoId);
                servicio.ActualizarAusenciasPorTiempo();
                return A_Dto(servicio, turno);
            }
        }

        public TurnoDto CancelarTurno(Guid turnoId)
        {
            lock (_sync)
            {
                var (servicio, _) = BuscarTurno(turnoId);
                return A_Dto(servicio, servicio.CancelarTurno(turnoId));
            }
        }

        public TurnoDto ReactivarTurno(Guid turnoId)
        {
            lock (_sync)
            {
                var (servicio, _) = BuscarTurno(turnoId);
                return A_Dto(servicio, servicio.ReactivarTurno(turnoId));
            }
        }

        public TurnoDto? LlamarSiguiente(string servicioId)
        {
            lock (_sync)
            {
                var servicio = BuscarServicio(servicioId);
                var turno = servicio.LlamarSiguiente();
                return turno == null ? null : A_Dto(servicio, turno);
            }
        }

        public TurnoDto FinalizarAtencion(string servicioId, Guid turnoId)
        {
            lock (_sync)
            {
                var servicio = BuscarServicio(servicioId);
                return A_Dto(servicio, servicio.FinalizarAtencion(turnoId));
            }
        }

        public TurnoDto MarcarAusente(string servicioId, Guid turnoId)
        {
            lock (_sync)
            {
                var servicio = BuscarServicio(servicioId);
                return A_Dto(servicio, servicio.MarcarAusente(turnoId));
            }
        }

        public ServicioDto CambiarPuestos(string servicioId, int puestos)
        {
            lock (_sync)
            {
                var servicio = BuscarServicio(servicioId);
                servicio.CambiarPuestosAbiertos(puestos);
                return new ServicioDto(
                    servicio.Id,
                    servicio.Nombre,
                    servicio.PuestosAbiertos,
                    servicio.Turnos.Count(t => t.Estado == EstadoTurno.EnEspera));
            }
        }

        public IReadOnlyList<TurnoDto> ObtenerColaServicio(string servicioId)
        {
            lock (_sync)
            {
                var servicio = BuscarServicio(servicioId);
                servicio.ActualizarAusenciasPorTiempo();
                return servicio.Turnos
                    .Where(t => t.EstaActivo)
                    .OrderBy(t => t.OrdenEnFila)
                    .Select(t => A_Dto(servicio, t))
                    .ToList();
            }
        }

        private ServicioFila BuscarServicio(string servicioId)
        {
            return _servicios.FirstOrDefault(s => s.Id.Equals(servicioId, StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException("Servicio no encontrado.");
        }

        private (ServicioFila, Turno) BuscarTurno(Guid turnoId)
        {
            foreach (var s in _servicios)
            {
                var turno = s.Turnos.FirstOrDefault(x => x.Id == turnoId);
                if (turno != null) return (s, turno);
            }
            throw new KeyNotFoundException("Turno no encontrado.");
        }

        private static TurnoDto A_Dto(ServicioFila servicio, Turno turno)
        {
            var (pos, est) = turno.Estado == EstadoTurno.EnEspera
                ? servicio.ObtenerPosicionYEstimado(turno.Id)
                : (null, null);

            int? minLlamado = turno.LlamadoEn.HasValue
                ? Math.Max(0, (int)Math.Floor((DateTimeOffset.UtcNow - turno.LlamadoEn.Value).TotalMinutes))
                : null;

            return new TurnoDto(
                turno.Id,
                turno.Codigo,
                servicio.Id,
                servicio.Nombre,
                turno.ClienteId,
                turno.ClienteNombre,
                turno.Tipo.ToString(),
                turno.Estado.ToString(),
                pos,
                est.HasValue ? (int)est.Value.TotalSeconds : null,
                minLlamado,
                turno.Estado == EstadoTurno.Ausente && turno.VecesReactivado == 0,
                turno.VecesReactivado);
        }


    }
}
