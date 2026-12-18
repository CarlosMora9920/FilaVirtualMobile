using System;
using System.Collections.Generic;
using System.Text;

namespace FilaVirtual.Domain.Models
{
    public class Turno
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        public required string Codigo { get; init; }
        public required string ServicioId { get; init; }
        public required string ClienteId { get; init; }
        public required string ClienteNombre { get; init; }
        public TipoTurno Tipo { get; init; }
        public EstadoTurno Estado { get; set; } = EstadoTurno.EnEspera;
        public long OrdenEnFila { get; set; }
        public DateTimeOffset CreadoEn { get; init; }
        public DateTimeOffset? LlamadoEn { get; set; }
        public DateTimeOffset? FinalizadoEn { get; set; }
        public int VecesReactivado { get; set; }

        public bool EstaActivo => Estado is EstadoTurno.EnEspera or EstadoTurno.Llamado or EstadoTurno.Ausente;
    }
}
