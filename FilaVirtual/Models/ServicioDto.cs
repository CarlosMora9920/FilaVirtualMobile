using System;
using System.Collections.Generic;
using System.Text;

namespace FilaVirtual.Models
{
    public class ServicioDto
    {
        public string Id { get; set; } = "";
        public string Nombre { get; set; } = "";
        public int PuestosAbiertos { get; set; }
        public int EnEspera { get; set; }
    }
}
