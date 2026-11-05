using ViewModels; 
namespace Views
{
    public partial class WelcomePage : ContentPage
    {
        public WelcomePage() : this(new WelcomeViewModel())
   
        {

        }

        // קבלת ה-ViewModel ישירות דרך Dependency Injection וחיבור ה-Binding Context
        public WelcomePage(WelcomeViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        /// <summary>
        /// אירוע מעבר למסך ההתחברות (Login)
        /// </summary>
        private async void OnLoginClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("LoginPage");
        }

        /// <summary>
        /// אירוע מעבר למסך הרישום (Register)
        /// </summary>
        //private async void OnRegisterClicked(object sender, EventArgs e)
        //{
        //    await Shell.Current.GoToAsync("RegisterPage");
        //}
    }
}
