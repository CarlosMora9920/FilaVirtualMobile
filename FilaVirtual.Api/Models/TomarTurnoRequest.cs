namespace FilaVirtual.Api.Models
{
    public class TomarTurnoRequest
    {
        public string ServicioId { get; set; } = string.Empty;
        public string ClienteId { get; set; } = string.Empty;
        public bool EsPreferencial { get; set; }
    }
}
