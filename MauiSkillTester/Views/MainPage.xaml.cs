using Models;
using Services;
using ViewModels;

namespace Views
{
	public partial class MainPage : ContentPage
	{
		/// <summary>
		/// בנאי ברירת מחדל המאפשר ל-MAUI DataTemplate ב-AppShell ליצור את הדף ללא קריסה
		/// </summary>
		public MainPage() : this(new MainViewModel(new SQLiteDatabaseService()))
		{
		}

		/// <summary>
		/// בנאי ראשי המקבל את ה-MainViewModel דרך Dependency Injection
		/// </summary>
		public MainPage(MainViewModel viewModel)
		{
			InitializeComponent();
			BindingContext = viewModel;
		}

		protected override async void OnAppearing()
		{
			base.OnAppearing();
			if (AppSession.CurrentUser == null)
			{
				await Shell.Current.GoToAsync("//WelcomePage");
				return;
			}
			if (BindingContext is MainViewModel viewModel)
			{
				viewModel.RefreshPermissions();
				await viewModel.LoadDataAsync();
			}
		}
	}
}
