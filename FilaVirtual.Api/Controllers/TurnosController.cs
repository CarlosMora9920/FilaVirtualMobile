using FilaVirtual.Api.Models;
using FilaVirtual.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FilaVirtual.Api.Controllers
{
    [ApiController]
    [Route("api")]
    public class TurnosController : ControllerBase
    {
        private readonly FilaStore _store;

        public TurnosController(FilaStore store) => _store = store;

        [HttpGet("clientes")]
        public IActionResult GetClientes() => Ok(_store.ObtenerClientes());

        [HttpGet("servicios")]
        public IActionResult GetServicios() => Ok(_store.ObtenerServicios());

        [HttpGet("turnos/cliente/{clienteId}")]
        public IActionResult GetTurnosCliente(string clienteId) =>
            Ok(_store.ObtenerTurnosActivosDeCliente(clienteId));

        [HttpGet("turnos/{turnoId:guid}")]
        public IActionResult GetTurno(Guid turnoId) => Ejecutar(() => Ok(_store.ObtenerTurno(turnoId)));

        [HttpPost("turnos")]
        public IActionResult TomarTurno([FromBody] TomarTurnoRequest request) =>
            Ejecutar(() =>
            {
                var turno = _store.TomarTurno(request);
                return CreatedAtAction(nameof(GetTurno), new { turnoId = turno.Id }, turno);
            });

        [HttpPost("turnos/{turnoId:guid}/cancelar")]
        public IActionResult Cancelar(Guid turnoId) => Ejecutar(() => Ok(_store.CancelarTurno(turnoId)));

        [HttpPost("turnos/{turnoId:guid}/reactivar")]
        public IActionResult Reactivar(Guid turnoId) => Ejecutar(() => Ok(_store.ReactivarTurno(turnoId)));

        private IActionResult Ejecutar(Func<IActionResult> accion)
        {
            try { return accion(); }
            catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }
    }
}
