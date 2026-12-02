using TrainingApp.Controllers;
using TrainingApp.Services;

namespace TrainingApp
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            Page rootPage = UserData.Instance.UserCreated
                ? new AppShell()
                : new SetupShell();

            return new Window(rootPage);
        }

        public static void HandleIncomingUri(string? uri)
        {
            if (string.IsNullOrWhiteSpace(uri))
                return;

            RoutineShareService.Instance.EnqueuePendingPayload(uri);
        }

        public static void ChangeToAppShell()
        {
            if (Current?.Windows.Count > 0)
            {
                Current.Windows[0].Page = new AppShell();
            }
        }

        public static void ChangeToSetup()
        {
            if (Current?.Windows.Count > 0)
            {
                Current.Windows[0].Page = new SetupShell();
            }
        }
    }
}
