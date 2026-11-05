using Services;
using ViewModels;

namespace Views
{
    public partial class RegisterPage : ContentPage
    {
        /// <summary>
        /// בנאי ברירת מחדל המאפשר ל-MAUI DataTemplate ב-AppShell ליצור את הדף ללא קריסה
        /// </summary>
        public RegisterPage() : this(new RegisterViewModel(new SQLiteDatabaseService()))
        {
        }

        // קבלת ה-ViewModel ישירות דרך Dependency Injection וחיבור ה-Binding Context
        public RegisterPage(RegisterViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
