using Services;
using ViewModels;


namespace Views
{
    public partial class LoginPage : ContentPage
    {

        /// <summary>
        /// בנאי ברירת מחדל המאפשר ל-MAUI DataTemplate ב-AppShell ליצור את הדף ללא קריסה
        /// </summary>
        public LoginPage() : this(new LoginViewModel(new SQLiteDatabaseService()))
        {
        }

        // קבלת ה-ViewModel ישירות דרך Dependency Injection וחיבור ה-Binding Context
        public LoginPage(LoginViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
