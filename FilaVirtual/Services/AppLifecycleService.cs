using System;
using System.Collections.Generic;
using System.Text;

namespace FilaVirtual.Services
{
    public class AppLifecycleService
    {
        public event Action? Resumed;

        public void NotificarPrimerPlano() => Resumed?.Invoke();
    }
}
