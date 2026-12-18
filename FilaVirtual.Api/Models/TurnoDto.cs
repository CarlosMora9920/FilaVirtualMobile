namespace FilaVirtual.Api.Models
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

        public TurnoDto() { }

        public TurnoDto(
            Guid id,
            string codigo,
            string servicioId,
            string servicioNombre,
            string clienteId,
            string clienteNombre,
            string tipo,
            string estado,
            int? posicion,
            int? estimadoSegundos,
            int? minutosDesdeLlamado,
            bool puedeReactivar,
            int vecesReactivado)
        {
            Id = id;
            Codigo = codigo;
            ServicioId = servicioId;
            ServicioNombre = servicioNombre;
            ClienteId = clienteId;
            ClienteNombre = clienteNombre;
            Tipo = tipo;
            Estado = estado;
            Posicion = posicion;
            EstimadoSegundos = estimadoSegundos;
            MinutosDesdeLlamado = minutosDesdeLlamado;
            PuedeReactivar = puedeReactivar;
            VecesReactivado = vecesReactivado;
        }
    }

}
