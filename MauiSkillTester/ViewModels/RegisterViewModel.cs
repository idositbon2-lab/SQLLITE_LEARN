using Models;
using Services;
using System.Windows.Input;


namespace ViewModels
{
    public class RegisterViewModel : BaseViewModel
    {
        private readonly IDatabaseService _databaseService;

        private string _username = string.Empty;
        private string _password = string.Empty;
        private string _confirmPassword = string.Empty;

        public string Username
        {
            get => _username;
            set
            {
                if (_username != value)
                {
                    _username = value;
                    OnPropertyChanged();
                    ((Command)RegisterCommand).ChangeCanExecute();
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
                    OnPropertyChanged(nameof(IsPasswordMatch)); // דוגמה להודעה ויזואלית בזמן אמת לחיווי לתלמיד
                    ((Command)RegisterCommand).ChangeCanExecute();
                }
            }
        }

        public string ConfirmPassword
        {
            get => _confirmPassword;
            set
            {
                if (_confirmPassword != value)
                {
                    _confirmPassword = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsPasswordMatch));
                    ((Command)RegisterCommand).ChangeCanExecute();
                }
            }
        }

        public bool IsPasswordMatch => !string.IsNullOrEmpty(Password) && Password == ConfirmPassword;

        public ICommand RegisterCommand { get; }

        public RegisterViewModel(IDatabaseService databaseService)
        {
            _databaseService = databaseService;

            Title = "הרשמה";

            RegisterCommand = new Command(
                execute: async () => await RegisterAsync(),
                canExecute: () => CanRegister());
        }

        private bool CanRegister()
        {
            return !IsLoading;
        }
       
        private async Task RegisterAsync()
        {
            if (IsLoading) return;

            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password) ||
                string.IsNullOrWhiteSpace(ConfirmPassword))
            {
                await ShowAlertAsync("שגיאה", "יש למלא את כל השדות", "אישור");
                return;
            }

            if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
            {
                await ShowAlertAsync("שגיאה", "הסיסמאות אינן תואמות", "אישור");
                return;
            }

            IsLoading = true;
            ((Command)RegisterCommand).ChangeCanExecute();

            try
            {
                var user = new User { Username = Username.Trim(), Password = Password };
                if (!await _databaseService.RegisterUserAsync(user))
                {
                    await ShowAlertAsync("שגיאה", "שם המשתמש כבר קיים במערכת", "אישור");
                    return;
                }

                Password = string.Empty;
                ConfirmPassword = string.Empty;
                await ShowAlertAsync("הצלחה", "החשבון נוצר. כעת ניתן להתחבר", "אישור");
                await Shell.Current.GoToAsync("//WelcomePage/LoginPage");
            }
            finally
            {
                IsLoading = false;
                ((Command)RegisterCommand).ChangeCanExecute();
            }
        }

    }
}
