using FilaVirtual.Api.Models;
using FilaVirtual.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FilaVirtual.Api.Controllers
{
    [ApiController]
    [Route("api/operador/{servicioId}")]
    public class OperadorController : ControllerBase
    {
        private readonly FilaStore _store;

        public OperadorController(FilaStore store) => _store = store;

        [HttpGet]
        public IActionResult VerCola(string servicioId) =>
            Ejecutar(() => Ok(_store.ObtenerColaServicio(servicioId)));

        [HttpPost("llamar-siguiente")]
        public IActionResult LlamarSiguiente(string servicioId) =>
            Ejecutar(() =>
            {
                var llamado = _store.LlamarSiguiente(servicioId);
                return llamado == null ? NoContent() : Ok(llamado);
            });

        [HttpPost("finalizar/{turnoId:guid}")]
        public IActionResult Finalizar(string servicioId, Guid turnoId) =>
            Ejecutar(() => Ok(_store.FinalizarAtencion(servicioId, turnoId)));

        [HttpPost("ausente/{turnoId:guid}")]
        public IActionResult MarcarAusente(string servicioId, Guid turnoId) =>
            Ejecutar(() => Ok(_store.MarcarAusente(servicioId, turnoId)));

        [HttpPut("puestos")]
        public IActionResult CambiarPuestos(string servicioId, [FromBody] CambiarPuestosRequest request) =>
            Ejecutar(() => Ok(_store.CambiarPuestos(servicioId, request.PuestosAbiertos)));

        private IActionResult Ejecutar(Func<IActionResult> accion)
        {
            try { return accion(); }
            catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
            catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        }
    }
}
