using Models;
using Views;

namespace MauiSkillTester
{
	public partial class AppShell : Shell
	{
		public AppShell()
		{
			InitializeComponent();
            // 2. רק לאחר מכן לרשום את הנתיבים:
            Routing.RegisterRoute("LoginPage", typeof(LoginPage));
            Routing.RegisterRoute("RegisterPage", typeof(RegisterPage));
        }

        protected override void OnNavigating(ShellNavigatingEventArgs args)
        {
            base.OnNavigating(args);
            if (AppSession.CurrentUser == null && args.CanCancel &&
                args.Target.Location.OriginalString.Split('/').Contains("MainPage"))
            {
                args.Cancel();
            }
        }

        /// <summary>
        /// אירוע התנתקות מתפריט ההמבורגר
        /// </summary>
        private async void OnLogoutMenuItemClicked(object sender, EventArgs e)
        {
            // 1. איפוס המשתמש המחובר בסשן הגלובלי
            AppSession.CurrentUser = null;

            // 2. סגירת התפריט וניווט חזרה למסך השער
            Shell.Current.FlyoutIsPresented = false;
            await Shell.Current.GoToAsync("//WelcomePage");
        }
    }
}
