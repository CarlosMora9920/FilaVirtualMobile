using FilaVirtual.Services;

namespace FilaVirtual
{
    public partial class App : Application
    {


        private readonly AppLifecycleService _lifecycle;

        public App(AppLifecycleService lifecycle)
        {
            InitializeComponent();
            _lifecycle = lifecycle;
        }

        protected override Microsoft.Maui.Controls.Window CreateWindow(IActivationState? activationState)
        {
            var window = new Microsoft.Maui.Controls.Window(new MainPage()) { Title = "FilaVirtual" };
            window.Resumed += (_, _) => _lifecycle.NotificarPrimerPlano();
            window.Activated += (_, _) => _lifecycle.NotificarPrimerPlano();
            return window;
        }
    }
}
