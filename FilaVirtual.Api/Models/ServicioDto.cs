namespace FilaVirtual.Api.Models
{
    public class ServicioDto
    {
        public string Id { get; set; } = "";
        public string Nombre { get; set; } = "";
        public int PuestosAbiertos { get; set; }
        public int EnEspera { get; set; }

        public ServicioDto() { }

        public ServicioDto(string id, string nombre, int puestosAbiertos, int enEspera)
        {
            Id = id;
            Nombre = nombre;
            PuestosAbiertos = puestosAbiertos;
            EnEspera = enEspera;
        }
    }
}
