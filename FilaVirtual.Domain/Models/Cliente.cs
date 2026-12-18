using System;
using System.Collections.Generic;
using System.Text;

namespace FilaVirtual.Domain.Models
{
    public class Cliente
    {
        public string Id { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;

        public Cliente() { }

        public Cliente(string id, string nombre)
        {
            Id = id;
            Nombre = nombre;
        }
    }
}
