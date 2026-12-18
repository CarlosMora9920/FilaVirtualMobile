using System;
using System.Collections.Generic;
using System.Text;

namespace FilaVirtual.Models
{
    public class TurnoDto
    {
        public Guid Id { get; set; }
        public string Codigo { get; set; } = "";
        public string ServicioId { get; set; } = "";
        public string ServicioNombre { get; set; } = "";
        public string ClienteId { get; set; } = "";
        public string ClienteNombre { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Estado { get; set; } = "";
        public int? Posicion { get; set; }
        public int? EstimadoSegundos { get; set; }
        public int? MinutosDesdeLlamado { get; set; }
        public bool PuedeReactivar { get; set; }
        public int VecesReactivado { get; set; }
    }
}
