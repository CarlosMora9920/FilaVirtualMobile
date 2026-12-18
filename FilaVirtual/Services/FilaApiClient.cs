using FilaVirtual.Models;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace FilaVirtual.Services
{
    public class FilaApiClient
    {
        private readonly HttpClient _http;

        public FilaApiClient(HttpClient http) => _http = http;

        public async Task<List<ClienteDto>> ObtenerClientesAsync() =>
            await _http.GetFromJsonAsync<List<ClienteDto>>("api/clientes") ?? [];

        public async Task<List<ServicioDto>> ObtenerServiciosAsync() =>
            await _http.GetFromJsonAsync<List<ServicioDto>>("api/servicios") ?? [];

        public async Task<List<TurnoDto>> ObtenerTurnosClienteAsync(string clienteId) =>
            await _http.GetFromJsonAsync<List<TurnoDto>>($"api/turnos/cliente/{clienteId}") ?? [];

        public async Task<TurnoDto> TomarTurnoAsync(string servicioId, string clienteId, bool esPreferencial)
        {
            var resp = await _http.PostAsJsonAsync("api/turnos", new { servicioId, clienteId, esPreferencial });
            return await LeerRespuestaAsync(resp);
        }

        public async Task<TurnoDto> CancelarTurnoAsync(Guid turnoId)
        {
            var resp = await _http.PostAsync($"api/turnos/{turnoId}/cancelar", null);
            return await LeerRespuestaAsync(resp);
        }

        public async Task<TurnoDto> ReactivarTurnoAsync(Guid turnoId)
        {
            var resp = await _http.PostAsync($"api/turnos/{turnoId}/reactivar", null);
            return await LeerRespuestaAsync(resp);
        }

        private static async Task<TurnoDto> LeerRespuestaAsync(HttpResponseMessage resp)
        {
            if (resp.IsSuccessStatusCode)
                return (await resp.Content.ReadFromJsonAsync<TurnoDto>())!;

            var texto = await resp.Content.ReadAsStringAsync();
            try
            {
                using var doc = JsonDocument.Parse(texto);
                if (doc.RootElement.TryGetProperty("error", out var err))
                    throw new InvalidOperationException(err.GetString());
            }
            catch (JsonException) { }

            throw new InvalidOperationException($"Error de API ({(int)resp.StatusCode}).");
        }
    }
}
