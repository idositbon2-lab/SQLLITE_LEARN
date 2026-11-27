using Services;
using Models;
using System.Windows.Input;


namespace ViewModels
{
    public class LoginViewModel : BaseViewModel
    {
        private readonly IDatabaseService _databaseService;



        private string _username = string.Empty;
        private string _password = string.Empty;

        public string Username
        {
            get => _username;
            set
            {
                if (_username != value)
                {
                    _username = value;
                    OnPropertyChanged();
                    ((Command)LoginCommand).ChangeCanExecute();
                }
            }
        }

        public string Password
        {
            get => _password;
            set
            {
                if (_password != value)
                {
                    _password = value;
                    OnPropertyChanged();
                    ((Command)LoginCommand).ChangeCanExecute();
                }
            }
        }

        public ICommand LoginCommand { get; }
        public ICommand NavigateToRegisterCommand { get; }

        public LoginViewModel(IDatabaseService databaseService)
        {
            _databaseService = databaseService;

            Title = "התחברות למערכת";

            LoginCommand = new Command(async () => await OnLoginAsync(), CanLogin);
            NavigateToRegisterCommand = new Command(async () => await OnNavigateToRegisterAsync());
        }

        private bool CanLogin()
        {
            return !IsLoading && !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);
        }









        private async Task OnLoginAsync()
        {
            if (IsLoading) return;

            IsLoading = true;
            ((Command)LoginCommand).ChangeCanExecute();

            try
            {
                var user = await _databaseService.GetUserAsync(Username.Trim());
                if (user == null || !string.Equals(user.Password, Password, StringComparison.Ordinal))
                {
                    await ShowAlertAsync("שגיאה", "שם משתמש או סיסמה שגויים", "אישור");
                    return;
                }

                AppSession.CurrentUser = new User { Id = user.Id, Username = user.Username, Role = user.Role };
                Password = string.Empty;
                await Shell.Current.GoToAsync("//MainPage");
            }
            finally
            {
                IsLoading = false;
                ((Command)LoginCommand).ChangeCanExecute();
            }
        }


        private async Task OnNavigateToRegisterAsync()
        {
            await Shell.Current.GoToAsync("RegisterPage");
        }
    }
}
