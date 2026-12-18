using FilaVirtual.Domain;
using FilaVirtual.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace FilaVirtual.Tests
{
    public class ServicioFilaTests
    {
        private sealed class FakeTimeProvider : TimeProvider
        {
            private DateTimeOffset _utcNow = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);
            public override DateTimeOffset GetUtcNow() => _utcNow;
            public void Avanzar(TimeSpan tiempo) => _utcNow = _utcNow.Add(tiempo);
        }

        [Fact]
        public void R2_Secuencia_P_N_P_P_P_N_LlamaDosPreferencialesYUnoNormal()
        {
            var servicio = new ServicioFila("caja", "Caja", "C", puestosAbiertos: 1);
            var secuencia = new[]
            {
            TipoTurno.Preferencial,
            TipoTurno.Normal,
            TipoTurno.Preferencial,
            TipoTurno.Preferencial,
            TipoTurno.Preferencial,
            TipoTurno.Normal
        };

            for (int i = 0; i < secuencia.Length; i++)
                servicio.TomarTurno(new Cliente($"c{i}", $"Cliente {i}"), secuencia[i]);

            var ordenLlamado = new List<string>();
            while (servicio.LlamarSiguiente() is { } t)
                ordenLlamado.Add($"{t.ClienteId}:{t.Tipo}");

            Assert.Equal(
                new[]
                {
                "c0:Preferencial",
                "c2:Preferencial",
                "c1:Normal",
                "c3:Preferencial",
                "c4:Preferencial",
                "c5:Normal"
                },
                ordenLlamado);
        }

        [Fact]
        public void R2_SoloPreferenciales_NoSeBloqueaSiNoHayNormales()
        {
            var servicio = new ServicioFila("caja", "Caja", "C", puestosAbiertos: 1);
            servicio.TomarTurno(new Cliente("1", "Uno"), TipoTurno.Preferencial);
            servicio.TomarTurno(new Cliente("2", "Dos"), TipoTurno.Preferencial);
            servicio.TomarTurno(new Cliente("3", "Tres"), TipoTurno.Preferencial);

            Assert.Equal("1", servicio.LlamarSiguiente()!.ClienteId);
            Assert.Equal("2", servicio.LlamarSiguiente()!.ClienteId);
            Assert.Equal("3", servicio.LlamarSiguiente()!.ClienteId);
            Assert.Null(servicio.LlamarSiguiente());
        }

        [Fact]
        public void R3_Estimado_SinHistorial_RetornaNull()
        {
            var servicio = new ServicioFila("caja", "Caja", "C", puestosAbiertos: 2);
            servicio.TomarTurno(new Cliente("1", "Uno"), TipoTurno.Normal);
            var t2 = servicio.TomarTurno(new Cliente("2", "Dos"), TipoTurno.Normal);

            var (posicion, estimado) = servicio.ObtenerPosicionYEstimado(t2.Id);

            Assert.Equal(2, posicion);
            Assert.Null(estimado);
        }

        [Fact]
        public void R3_Estimado_ConHistorial_DependeDeHistorialYPuestosAbiertos()
        {
            var historial = new[] { TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(6) }; // promedio 5 min
            var servicio = new ServicioFila("caja", "Caja", "C", puestosAbiertos: 1, historialInicial: historial);

            servicio.TomarTurno(new Cliente("1", "Uno"), TipoTurno.Normal);
            servicio.TomarTurno(new Cliente("2", "Dos"), TipoTurno.Normal);
            var t3 = servicio.TomarTurno(new Cliente("3", "Tres"), TipoTurno.Normal); // 2 turnos delante

            var (pos1Puesto, est1Puesto) = servicio.ObtenerPosicionYEstimado(t3.Id);
            Assert.Equal(3, pos1Puesto);
            Assert.Equal(TimeSpan.FromMinutes(10), est1Puesto);

            servicio.CambiarPuestosAbiertos(2);
            var (_, est2Puestos) = servicio.ObtenerPosicionYEstimado(t3.Id);
            Assert.Equal(TimeSpan.FromMinutes(5), est2Puestos);
        }

        [Fact]
        public void R4_AusenciaTras3Minutos_ReactivacionUnica_YPasoAlFinalDeLaFila()
        {
            var clock = new FakeTimeProvider();
            var servicio = new ServicioFila("sac", "Servicio al cliente", "S", puestosAbiertos: 1, timeProvider: clock);

            var t1 = servicio.TomarTurno(new Cliente("1", "Ana"), TipoTurno.Normal);
            var t2 = servicio.TomarTurno(new Cliente("2", "Luis"), TipoTurno.Normal);

            servicio.LlamarSiguiente(); // llama a Ana (t1)
            clock.Avanzar(TimeSpan.FromMinutes(3));
            servicio.ActualizarAusenciasPorTiempo();

            Assert.Equal(EstadoTurno.Ausente, t1.Estado);

            // Reactiva una vez -> pasa al final de la fila (detrás de Luis)
            servicio.ReactivarTurno(t1.Id);
            Assert.Equal(EstadoTurno.EnEspera, t1.Estado);
            Assert.Equal(1, t1.VecesReactivado);

            var primero = servicio.LlamarSiguiente();
            Assert.Equal(t2.Id, primero!.Id);

            // Si vuelve a ausentarse, ya no puede reactivar una segunda vez
            var segundo = servicio.LlamarSiguiente();
            Assert.Equal(t1.Id, segundo!.Id);
            clock.Avanzar(TimeSpan.FromMinutes(3));

            Assert.Throws<InvalidOperationException>(() => servicio.ReactivarTurno(t1.Id));
        }

        [Fact]
        public void R1_Y_R6_UnTurnoActivoPorServicio_Y_CancelarLiberaAlCliente()
        {
            var servicio = new ServicioFila("caja", "Caja", "C", puestosAbiertos: 3);
            var ana = new Cliente("1", "Ana");

            var t1 = servicio.TomarTurno(ana, TipoTurno.Normal);
            Assert.Throws<InvalidOperationException>(() => servicio.TomarTurno(ana, TipoTurno.Preferencial));

            servicio.CancelarTurno(t1.Id);
            Assert.Equal(EstadoTurno.Cancelado, t1.Estado);

            var t2 = servicio.TomarTurno(ana, TipoTurno.Preferencial);
            Assert.Equal(EstadoTurno.EnEspera, t2.Estado);
        }
    }
}
